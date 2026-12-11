using System;
using System.Reflection;
using UnityEngine;

/// <summary>Slot penyusunan serta tombol navigasi. Bisa dipilih lewat mouse atau XR Simple Interactable.</summary>
public sealed class VRSuratPuzzleTarget : MonoBehaviour
{
    public enum Kind { Slot, KembaliLevel, Selanjutnya, LihatSurat, TutupSurat, Ulangi, MenuUtama }
    public Kind kind;
    public int slotId;
    public VRSuratPuzzleController puzzle;
    private Component simpleInteractable;
    private PropertyInfo selectedProperty;
    private bool oldSelect;

    void Awake()
    {
        foreach (Component c in GetComponents<Component>())
        {
            if (c == null || c.GetType().Name != "XRSimpleInteractable") continue;
            simpleInteractable = c;
            selectedProperty = c.GetType().GetProperty("isSelected", BindingFlags.Public | BindingFlags.Instance);
            break;
        }
    }

    void Update()
    {
        if (puzzle == null || simpleInteractable == null || selectedProperty == null) return;
        bool now = false;
        try { now = (bool)selectedProperty.GetValue(simpleInteractable, null); }
        catch { }
        if (now && !oldSelect) Press();
        oldSelect = now;
    }

    public void Press()
    {
        if (puzzle == null) return;
        puzzle.HandleTarget(this);
    }
}
