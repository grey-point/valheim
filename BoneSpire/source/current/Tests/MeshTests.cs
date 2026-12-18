using GreyPoint.BoneSpire;
string assets=args.Single();
int checks=0;
void Check(bool pass,string name){if(!pass)throw new InvalidDataException(name);checks++;}
foreach (bool greater in new[]{true,false})
{
    int capacity=SpireRules.Capacity(greater,50);
    Check(capacity==(greater?900:200),"Standard capacity");
    foreach (int count in Enumerable.Range(0,capacity+1))
    {
        int stage=SpireRules.Stage(count,greater);
        int floor=count*20/capacity;
        Check(stage==(!greater && count>0 ? Math.Max(1,floor) : floor),"Count drives all growth thresholds");
    }
    Check(SpireRules.Stage(int.MaxValue,greater)==20 && SpireRules.Stage(-1,greater)==0,"Old overflow contents clamp display");
}
foreach(string path in Directory.EnumerateFiles(assets,"*.bsm"))
{
    var model=BakedMeshData.Read(path);
    if(Path.GetFileName(path)=="hanger.bsm") {
        var rope=model.Single();
        var heights=rope.Vertices.Where((_,i)=>i%6==1);
        Check(rope.Kind==1 && rope.Material==3 && heights.Min() < -LanternFit.Drop && heights.Max()>.15f,"Rope reaches beam and lamp"); continue;
    }
    Check(model.All(p=>Path.GetFileName(path).StartsWith("greater")?p.Kind==3:p.Kind==1||p.Kind==2),"Correct exterior");
    var tiers=model.Select(p=>(int)p.Tier).Distinct().Order().ToArray();
    Check(tiers[0]==1 && tiers[^1]==20,Path.GetFileName(path)+" must cover the first and last growth stages");
    if(Path.GetFileName(path).StartsWith("greater"))
    {
        var slots=BakedMeshData.Read(Path.Combine(assets,"greater.bsm")).Select(p=>(p.Tier,p.Kind,p.Material)).ToHashSet();
        Check(model.All(p=>slots.Contains((p.Tier,p.Kind,p.Material))),"LOD slots exist");
        foreach(int tier in Enumerable.Range(1,20))
            Check(model.Any(p=>p.Tier==tier && p.Kind==3 && p.Material==7),"Skulls at every stage");
        for(int i=0;i<8;i+=2)
        {
            double y=4.2+i*1.8,r=2.55*(1-.79*Math.Pow(y/20,.982))+.925,a=i*Math.PI/4+.13;
            double min=1000;
            foreach(var part in model)
            {
                var v=part.Vertices;
                for(int j=0;j<v.Length;j+=6)
                {
                    if(v[j+1]<y-1.13 || v[j+1]>y+.29) continue;
                    double dx=v[j]-r*Math.Sin(a),dz=v[j+2]-r*Math.Cos(a);
                    min=Math.Min(min,dx*dx+dz*dz);
                }
            }
            Check(min>Math.Pow(LanternFit.MaxRadius+.02,2),"Free lantern path "+path+" mount "+i+" "+Math.Sqrt(min));
        }
    }
    if(Path.GetFileName(path).StartsWith("lesser"))
    {
        Check(tiers[0]==1,"Empty Lesser carries no bones or lashings");
        for(int stage=1;stage<=20;stage++)
        {
            var active=model.Where(p=>p.Tier<=stage).ToArray();
            Check(active.Any(p=>p.Kind==2), "Every positive stage has visible bones");
            if (!path.EndsWith("_lod2.bsm")) Check(active.Any(p=>p.Kind==1),"Near-detail lashings accompany bones");
            float top=float.MinValue;
            foreach (var part in active)
                for(int i=1;i<part.Vertices.Length;i+=6) top=Math.Max(top,part.Vertices[i]);
            Check(top<=SpireRules.LesserHeight(stage)+.1f, "Lesser covering fits its extended timber: "+path+" at "+stage);
        }
    }
}
Check(LanternFit.Axis(.39f,.39f,.73f)==2 && LanternFit.Axis(.38f,.71f,.38f)==1 && LanternFit.Axis(.78f,.46f,.46f)==0,"Orient stock and alternate meshes");
Check(LanternFit.Scale(.39f,.72f,.39f)==1f && LanternFit.Scale(.68f,.92f,.68f)<.71f,"Fit with clearance");
Check(LanternFit.Drop>.38f && LanternFit.Drop+.91f<1.37f,"Rope length and clearance");
Console.WriteLine($"PASS {checks} fragment thresholds and baked-model checks.");
