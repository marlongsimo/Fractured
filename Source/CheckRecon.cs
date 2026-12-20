using System;
class CheckRecon {
    static void Check(bool state,string label) { if(!state) throw new Exception(label); }
    static void Main() {
        Check(!ReconRules.Detect(false,.79f,2,2,true),"folded");
        Check(ReconRules.Detect(false,.8f,7,.35f,true),"edge");
        Check(!ReconRules.Detect(false,1,7.01f,1,true),"far");
        Check(!ReconRules.Detect(false,1,3,0,true),"still");
        Check(!ReconRules.Detect(false,12,1,1,true),"expired");
        Check(!ReconRules.Detect(false,2,1,2,false),"cover");
        Check(ReconRules.Detect(true,0,10,0,true),"probe stationary");
        Check(!ReconRules.Detect(true,0,10.1f,0,true),"probe range");
        Check(!ReconRules.Detect(true,0,1,0,false),"probe cover");
        float mark=ReconRules.Mark(5,0,true);
        Check(mark==8 && ReconRules.Mark(6,mark,false)==8 && ReconRules.Mark(7,mark,false)==8.5f,"refresh");
    }
}
