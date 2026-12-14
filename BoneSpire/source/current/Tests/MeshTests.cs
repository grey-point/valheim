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
    var tiers=model.Select(p=>(int)p.Tier).Distinct().Order().ToArray();
    if (Path.GetFileName(path)=="trophy-halo.bsm")
    {
        Check(tiers.SequenceEqual(new[]{0,1,2,3,4,5}),"One permanent backing and five ornament stages");
        for (int i=1;i<=5;i++) Check(model.Any(v=>v.Tier==i && v.Kind==1) && model.Any(v=>v.Tier==i && v.Kind==2),"Every stage has bone and shared bindings");
        continue;
    }
    Check(tiers[0]==1 && tiers[^1]==20,Path.GetFileName(path)+" must cover the first and last growth stages");
    if(Path.GetFileName(path).StartsWith("lesser") && !Path.GetFileName(path).Contains("lod"))
    {
        int previous=0;
        for(int stage=0;stage<=20;stage++)
        {
            float top=0;
            foreach(var part in model.Where(v=>v.Kind==2 && v.Tier<=stage))
                for(int j=1;j<part.Vertices.Length;j+=6) top=Math.Max(top,part.Vertices[j]);
            int halo=SpireRules.OrnamentStage(top,5.65f);
            Check(halo>=previous && (top>5.55f || halo==0) && (stage<20 || halo==5),"Reversible halo follows actual shaft height");
            previous=halo;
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
Console.WriteLine($"PASS {checks} fragment thresholds and baked-model checks.");
