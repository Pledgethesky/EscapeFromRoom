using System;
using UnityEngine;

[Serializable]
public sealed class WorldTransformPair
{
    public Transform reality;
    public Transform crystal;
    [NonSerialized] public Vector3 realityPosition, crystalPosition, realityScale, crystalScale;
    [NonSerialized] public Quaternion realityRotation, crystalRotation;
    public void Capture()
    {
        realityPosition=reality.localPosition; realityRotation=reality.localRotation; realityScale=reality.localScale;
        crystalPosition=crystal.localPosition; crystalRotation=crystal.localRotation; crystalScale=crystal.localScale;
    }
}
[Serializable]
public sealed class WorldColorPair
{
    public CandleToggle reality;
    public CandleToggle crystal;
    [NonSerialized] public Action<CandleToggle> realityChanged, crystalChanged;
}

public sealed class WorldRules : MonoBehaviour
{
    [SerializeField] private WorldTransformPair[] objects;
    [SerializeField] private WorldColorPair[] colors;
    private CrystalWorldTravel travel;
    private bool initialized;
    private bool copyingColor;
    private void Awake()
    {
        travel=GetComponent<CrystalWorldTravel>();
        foreach(var pair in colors)
        {
            pair.realityChanged=source=>CopyColor(source,pair.crystal);
            pair.crystalChanged=source=>CopyColor(source,pair.reality);
            pair.reality.StateChanged+=pair.realityChanged;
            pair.crystal.StateChanged+=pair.crystalChanged;
        }
    }
    private void Start()
    {
        foreach(var pair in colors)CopyColor(pair.reality,pair.crystal);
        Synchronize();
    }
    private void CopyColor(CandleToggle source,CandleToggle target)
    {
        if(copyingColor)return;
        copyingColor=true;
        try { target.SetLinkedState(source.IsLit,source.FlameColor); }
        finally { copyingColor=false; }
    }
    private void LateUpdate() { Synchronize(); }
    public void Synchronize()
    {
        if(!initialized){foreach(var pair in objects)pair.Capture();initialized=true;}
        foreach(var p in objects)
        {
            bool r=p.reality.localPosition!=p.realityPosition || p.reality.localRotation!=p.realityRotation || p.reality.localScale!=p.realityScale;
            bool c=p.crystal.localPosition!=p.crystalPosition || p.crystal.localRotation!=p.crystalRotation || p.crystal.localScale!=p.crystalScale;
            if(r||c)
            {
                bool useCrystal=c&&(!r||travel.IsInside);
                var from=useCrystal?p.crystal:p.reality;var to=useCrystal?p.reality:p.crystal;
                to.localPosition=from.localPosition;to.localRotation=from.localRotation;to.localScale=from.localScale;
            }
            p.Capture();
        }
    }
    private void OnDestroy()
    {
        foreach(var pair in colors)
        {
            if(pair.reality!=null)pair.reality.StateChanged-=pair.realityChanged;
            if(pair.crystal!=null)pair.crystal.StateChanged-=pair.crystalChanged;
        }
    }
}
