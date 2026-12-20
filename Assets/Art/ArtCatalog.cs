using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Role to model map used by the editor assembler. A missing catalog entry or model means the assembler keeps the
/// plain primitive for that role, so the project still builds without the third-party files.
/// </summary>
public class ArtCatalog : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public string role;
        public GameObject model;
    }

    public List<Entry> entries = new List<Entry>();

    public GameObject Get(string role)
    {
        Entry entry = entries.Find(e => e.role == role);
        return entry != null ? entry.model : null;
    }
}
