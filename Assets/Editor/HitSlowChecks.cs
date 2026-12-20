using UnityEditor;
using UnityEngine;

static class HitSlowChecks
{
    [MenuItem("Tools/Fractured/Test Hit Slow")]
    static void Check()
    {
        var slow=new HitSlow();
        void Expect(float t,float expected) {
            if(Mathf.Abs(slow.Reduction(t)-expected)>.0001f)
                throw new System.Exception("Hit slow failed at "+t);
        }
        Expect(0,0);
        slow.Apply(WeaponClass.Rifle,1);
        Expect(1,.28f);
        Expect(1.2625f,.14f);
        Expect(1.36f,0);
        slow.Apply(WeaponClass.Sniper,2);
        slow.Apply(WeaponClass.SMG,2.1f);
        Expect(2.1f,.45f);
        slow.Apply(WeaponClass.Rifle,2.4f);
        Expect(2.4f,.28f);
        for(int i=0;i<30;i++) slow.Apply(WeaponClass.Rifle,2.55f);
        Expect(2.65f,.28f);
        Expect(2.91f,0);
        slow.Apply(WeaponClass.Shotgun,3);
        Expect(3,.36f);
        slow.Clear();
        Expect(3,0);
        Debug.Log("Hit slow checks passed.");
    }
}
