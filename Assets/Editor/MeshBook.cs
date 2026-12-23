using UnityEngine;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>Holds the generated meshes. Exists so Unity stores them as compact binary, not text.</summary>
    [PreferBinarySerialization]
    public class MeshBook : ScriptableObject { }
}
