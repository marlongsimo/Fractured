using UnityEngine;

public sealed class ShieldCells : MonoBehaviour
{
    [SerializeField] Renderer leftLens, rightLens;
    [SerializeField, Range(0,50)] int points = 50;
    MaterialPropertyBlock block;
    public void Bind(Renderer left, Renderer right)
    {
        leftLens=left; rightLens=right; SetPoints(points);
    }
    void OnEnable() => SetPoints(points);
    public void SetPoints(int value)
    {
        points=Mathf.Clamp(value,0,50);
        Apply(leftLens,points>0);
        Apply(rightLens,points>25);
    }
    void Apply(Renderer lens,bool on)
    {
        if(!lens) return;
        if(block==null) block=new MaterialPropertyBlock();
        lens.GetPropertyBlock(block);
        block.SetColor("_EmissionColor",on ? Color.white*3.3f : Color.black);
        lens.SetPropertyBlock(block);
    }
}
