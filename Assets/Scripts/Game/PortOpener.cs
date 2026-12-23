using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Asks the router at home to let friends in while you host (the standard way games do it, UPnP), so nobody has to
    /// change router settings by hand. Only runs when the host has switched it on, only for the game's own port, and the
    /// door closes again when the session ends. If the game crashes, the router closes it by itself after two hours.
    /// </summary>
    public static class PortOpener
    {
        public enum State { Off, Asking, Open, Failed }
        public static State Now { get; private set; }

        /// <summary>What went wrong, in words.</summary>
        public static string Trouble { get; private set; } = "";

        /// <summary>What friends type in to join over the internet. Never shown on screen, in case somebody is streaming.</summary>
        public static string Address { get; private set; } = "";

        /// <summary>Test hook: talk to this pretend router instead of looking for the real one.</summary>
        public static string DevRouter;

        const int LeaseSeconds = 7200, RenewSeconds = 3000;

        class Router { public string control, type, me; }
        static Router router;
        static int port, turn; // turn: which session an answer belongs to
        static float renewAt;
        static bool forGood; // this router only knows doors that stay open until they're closed

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            (Now, Trouble, Address, router) = (State.Off, "", "", null);
            Application.quitting -= CloseNow;
            Application.quitting += CloseNow;
        }

        public static void Open(int gamePort)
        {
            Close();
            port = gamePort;
            Now = State.Asking;
            int mine = ++turn;
            Task.Run(() =>
            {
                Router r = null;
                string trouble = null, outside = "";
                try
                {
                    r = Find();
                    if (r == null) trouble = "Your router didn't answer. It may have UPnP switched off.";
                    else
                    {
                        outside = Ask(r, "GetExternalIPAddress", "", "NewExternalIPAddress");
                        if (!IPAddress.TryParse(outside, out var ip) || !Public(ip)) trouble = "Your internet provider shares one address between several homes, so friends can't reach this PC directly.";
                        else Map(r, gamePort);
                    }
                }
                catch (Exception e) { trouble = Explain(e); }
                lock (typeof(PortOpener))
                {
                    if (mine != turn) { if (trouble == null) Unmap(r, gamePort); return; } // the session ended in the meantime
                    if (trouble != null) { (Now, Trouble) = (State.Failed, trouble); return; }
                    router = r;
                    Address = $"{outside}:{gamePort}";
                    renewAt = RenewSeconds;
                    Now = State.Open;
                }
            });
        }

        /// <summary>Call every frame while hosting: the router wants to be asked again now and then.</summary>
        public static void Tick(float dt)
        {
            if (Now != State.Open || forGood || (renewAt -= dt) > 0f) return;
            renewAt = RenewSeconds;
            var (r, p) = (router, port);
            Task.Run(() => { try { Map(r, p); } catch (Exception e) { Debug.LogWarning("The router didn't keep the port open: " + e.Message); } });
        }

        public static void Close()
        {
            Router r;
            int p = port;
            lock (typeof(PortOpener))
            {
                turn++;
                r = router;
                (Now, Trouble, Address, router) = (State.Off, "", "", null);
            }
            if (r != null) Task.Run(() => Unmap(r, p));
        }

        static void CloseNow()
        {
            var (r, p) = (router, port);
            router = null;
            if (r != null) Task.Run(() => Unmap(r, p)).Wait(1500);
        }

        /// <summary>This PC's address at home, for friends in the same house.</summary>
        public static string HomeAddress
        {
            get
            {
                try
                {
                    // Nothing is sent: this only asks Windows which network card it would use.
                    using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
                    {
                        s.Connect("192.0.2.1", 9);
                        return ((IPEndPoint)s.LocalEndPoint).Address.ToString();
                    }
                }
                catch (SocketException) { return "127.0.0.1"; }
            }
        }

        /// <summary>Test hook: is there a router, and could friends reach it? Only asks; opens nothing.</summary>
        public static string DevLook()
        {
            try
            {
                var r = Find();
                if (r == null) return "no router answered";
                return IPAddress.TryParse(Ask(r, "GetExternalIPAddress", "", "NewExternalIPAddress"), out var ip) && Public(ip) ? "found a router, and friends could reach it" : "found a router with a shared address";
            }
            catch (Exception e) { return e.GetType().Name + ": " + e.Message; }
        }

        // ---------- Talking to the router ----------

        static Router Find()
        {
            string me = HomeAddress;
            if (DevRouter != null) return Describe(new Uri(DevRouter), me);
            using (var udp = new UdpClient(new IPEndPoint(IPAddress.Parse(me), 0)))
            {
                udp.Client.ReceiveTimeout = 700;
                var to = new IPEndPoint(IPAddress.Parse("239.255.255.250"), 1900);
                for (int go = 0; go < 4; go++)
                {
                    foreach (var kind in new[] { "InternetGatewayDevice:1", "InternetGatewayDevice:2" })
                    {
                        var ask = Encoding.ASCII.GetBytes($"M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\nMAN: \"ssdp:discover\"\r\nMX: 1\r\nST: urn:schemas-upnp-org:device:{kind}\r\n\r\n");
                        udp.Send(ask, ask.Length, to);
                    }
                    try
                    {
                        while (true)
                        {
                            var from = new IPEndPoint(IPAddress.Any, 0);
                            var where = Regex.Match(Encoding.ASCII.GetString(udp.Receive(ref from)), @"(?im)^location:\s*(\S+)");
                            // Only a router in this house, answering for itself
                            if (!where.Success || !Uri.TryCreate(where.Groups[1].Value, UriKind.Absolute, out var uri) || uri.Host != from.Address.ToString() || Public(from.Address)) continue;
                            var r = Describe(uri, me);
                            if (r != null) return r;
                        }
                    }
                    catch (SocketException) { } // nobody else answered: ask again
                }
            }
            return null;
        }

        static Router Describe(Uri at, string me)
        {
            string page = Fetch(at, null, null);
            foreach (Match s in Regex.Matches(page, "<service>(.*?)</service>", RegexOptions.Singleline))
            {
                string type = Regex.Match(s.Value, "<serviceType>(.*?)</serviceType>").Groups[1].Value.Trim(), control = Regex.Match(s.Value, "<controlURL>(.*?)</controlURL>").Groups[1].Value.Trim();
                if (!type.Contains(":WANIPConnection:") && !type.Contains(":WANPPPConnection:")) continue;
                var full = new Uri(at, control);
                if (full.Host == at.Host) return new Router { control = full.ToString(), type = type, me = me };
            }
            return null;
        }

        static void Map(Router r, int p)
        {
            string Args(int lease) =>
                $"<NewRemoteHost></NewRemoteHost><NewExternalPort>{p}</NewExternalPort><NewProtocol>UDP</NewProtocol><NewInternalPort>{p}</NewInternalPort><NewInternalClient>{r.me}</NewInternalClient>" +
                $"<NewEnabled>1</NewEnabled><NewPortMappingDescription>Orbital Janitors</NewPortMappingDescription><NewLeaseDuration>{lease}</NewLeaseDuration>";
            try { Ask(r, "AddPortMapping", Args(LeaseSeconds), null); forGood = false; }
            catch (RouterSaidNo e) when (e.code == 725) { Ask(r, "AddPortMapping", Args(0), null); forGood = true; }
        }

        static void Unmap(Router r, int p)
        {
            try { Ask(r, "DeletePortMapping", $"<NewRemoteHost></NewRemoteHost><NewExternalPort>{p}</NewExternalPort><NewProtocol>UDP</NewProtocol>", null); }
            catch (Exception e) { Debug.LogWarning("The router didn't close the port: " + e.Message); }
        }

        class RouterSaidNo : Exception
        {
            public readonly int code;
            public RouterSaidNo(int code) : base("router error " + code) => this.code = code;
        }

        static string Ask(Router r, string action, string args, string answer)
        {
            string page = Fetch(new Uri(r.control), $"\"{r.type}#{action}\"",
                "<?xml version=\"1.0\"?>\r\n<s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" s:encodingStyle=\"http://schemas.xmlsoap.org/soap/encoding/\">" +
                $"<s:Body><u:{action} xmlns:u=\"{r.type}\">{args}</u:{action}></s:Body></s:Envelope>\r\n");
            return answer == null ? "" : Regex.Match(page, $"<{answer}>(.*?)</{answer}>").Groups[1].Value.Trim();
        }

        static string Fetch(Uri at, string soap, string body)
        {
            var q = (HttpWebRequest)WebRequest.Create(at);
            q.Proxy = null;
            q.Timeout = q.ReadWriteTimeout = 4000;
            q.KeepAlive = false;
            if (body != null)
            {
                q.Method = "POST";
                q.ContentType = "text/xml; charset=\"utf-8\"";
                q.Headers.Add("SOAPAction", soap);
                q.ServicePoint.Expect100Continue = false;
                var bytes = Encoding.UTF8.GetBytes(body);
                using (var s = q.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
            }
            try
            {
                using (var a = q.GetResponse()) using (var read = new StreamReader(a.GetResponseStream())) return read.ReadToEnd();
            }
            catch (WebException e) when (e.Response != null)
            {
                using (var read = new StreamReader(e.Response.GetResponseStream()))
                {
                    var code = Regex.Match(read.ReadToEnd(), @"<errorCode>\s*(\d+)");
                    if (code.Success) throw new RouterSaidNo(int.Parse(code.Groups[1].Value));
                }
                throw;
            }
        }

        static string Explain(Exception e)
        {
            Debug.LogWarning("Opening the port: " + e.Message);
            if (e is RouterSaidNo no)
                return no.code == 718 ? $"Another device at home is already using port {port}. Pick a different port and host again." : "Your router said no. It may not allow games to open ports.";
            return "Your router didn't answer properly.";
        }

        /// <summary>An address the rest of the internet can reach.</summary>
        static bool Public(IPAddress ip)
        {
            var b = ip.GetAddressBytes();
            if (b.Length != 4) return false;
            return !(b[0] == 10 || b[0] == 127 || b[0] == 0 || b[0] >= 224 || (b[0] == 172 && b[1] >= 16 && b[1] < 32) || (b[0] == 192 && b[1] == 168) || (b[0] == 100 && b[1] >= 64 && b[1] < 128) || (b[0] == 169 && b[1] == 254));
        }
    }
}
