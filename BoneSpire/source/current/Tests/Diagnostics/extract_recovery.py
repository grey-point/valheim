"""Extract native destruction methods from locally decompiled Container.cs and WearNTear.cs."""
import argparse
from pathlib import Path

def method(source, signature):
    start=source.index(signature); depth=0
    for end in range(source.index('{',start),len(source)):
        depth+=(source[end]=='{')-(source[end]=='}')
        if depth==0:return source[start:end+1]
    raise ValueError(signature)

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    for name in ('container','wear','output'):parser.add_argument(name,type=Path)
    args=parser.parse_args();container=args.container.read_text();wear=args.wear.read_text()
    methods=[method(container,s) for s in ('private void Save()','private bool Load()','private void DropAllItems()','private void OnDestroyed()')]
    methods[1]=methods[1].replace('private bool Load()','private bool LoadNative()',1)
    damage=[method(wear,s) for s in ('public bool ApplyDamage(','private void RPC_Remove(','private void Destroy(')]
    args.output.parent.mkdir(exist_ok=True,parents=True)
    args.output.write_text('using UnityEngine;\nusing System.Collections.Generic;\npublic partial class Container {\n'+'\n'.join(methods)+'\n}\npublic partial class WearNTear {\n'+'\n'.join(damage)+'\n}\n')
