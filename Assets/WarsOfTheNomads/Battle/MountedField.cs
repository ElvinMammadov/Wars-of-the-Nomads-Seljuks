using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WarsOfTheNomads
{
    // Projection only: BannerBattle remains the authority on position, morale and orders.
    internal sealed class MountedField
    {
        readonly GameObject world=new GameObject("Mounted practice field");
        readonly ValleyArt art; readonly Camera camera; readonly List<Mesh> owned=new List<Mesh>();
        readonly Transform[] groups=new Transform[6], rings=new Transform[6], goals=new Transform[3];
        readonly float[] lastPose = new float[6];
        readonly Transform[,,] legs=new Transform[6,3,4];readonly Animator[,] riders=new Animator[6,3];
        const float Width=18, Depth=11, CenterX=0, CenterZ=0;
        static Vector3 Ground(float x,float z)=>new Vector3(x,.04f,z);
        static Vector3 World(float x,float y)=>Ground(CenterX+(x-.5f)*Width,CenterZ+(.5f-y)*Depth);
        static Transform Child(Transform parent,string name){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
        public MountedField(){art=new ValleyArt(world.transform,includeHouseholds:false);art.Group.gameObject.SetActive(false);
            var terrain=new ValleyMesh();DryPass.Draw(terrain);terrain.Bake(world.transform,"Dry pass terrain",art.Paint,owned);
            camera=Child(world.transform,"Practice camera").gameObject.AddComponent<Camera>();camera.depth=20;camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(200,193,168,255);camera.transform.rotation=Quaternion.Euler(46,0,0);
            camera.transform.position=World(.5f,.5f)-camera.transform.forward*30;
            var zone=new ValleyMesh(); for(int i=0;i<64;i++){
                Vector3 Edge(int j,float radius){float a=j*Mathf.PI/32;return World(.5f+radius*Mathf.Cos(a),.5f+radius*Mathf.Sin(a));}
                float r=BannerBattle.Radius;zone.Quad(Edge(i,r),Edge(i+1,r),Edge(i+1,r-.009f),Edge(i,r-.009f),0xf3d89d);
            }zone.Bake(world.transform,"Pasture boundary",art.Paint,owned);
            var pole=new ValleyMesh();pole.Box(Vector3.zero,new Vector3(.08f,1.6f,.08f),0x644932);pole.Triangle(Vector3.up*1.6f,new Vector3(.74f,1.39f,0),Vector3.up*1.13f,0xe4ad63);pole.Bake(world.transform,"Pasture banner",art.Paint,owned).position=World(.5f,.5f);
            for(int i=0;i<6;i++){
                groups[i]=Child(world.transform,i<3?"Seljuk formation":"Rival formation");groups[i].rotation=Quaternion.Euler(0,i<3?90:-90,0);
                for(int j=0;j<3;j++){int role=i%3==1?3+j%2:j;var horse=art.CopyMount(role,groups[i]);horse.localPosition=new Vector3((j-1)*.7f,0,j==1?.5f:-.4f);horse.localScale=Vector3.one*.74f;
                    int k=0;foreach(Transform part in horse)if(part.name=="Leg")legs[i,j,k++]=part;riders[i,j]=horse.GetComponentInChildren<Animator>();
                }
                var flag=new ValleyMesh();flag.Box(Vector3.zero,new Vector3(.055f,1.8f,.055f),0x675442);
                if(i<3)flag.Triangle(Vector3.up*1.82f,new Vector3(0,1.62f,.64f),Vector3.up*1.42f,0x216663);
                else flag.Box(Vector3.up*1.42f+Vector3.forward*.23f,new Vector3(.04f,.4f,.46f),0xa14533);
                flag.Bake(groups[i],"Squad standard",art.Paint,owned);
                rings[i]=Object.Instantiate(art.Selection,groups[i],false);rings[i].localScale=Vector3.one*.64f;
                if(i<3)goals[i]=Object.Instantiate(art.Marker,world.transform,false);
            }
        }
        public Vector2 PanelPosition(VisualElement root,Vector3 point){var v=camera.WorldToViewportPoint(point);var b=root.panel.visualTree.worldBound;return new Vector2(b.x+v.x*b.width,b.y+(1-v.y)*b.height);}
        public Vector2 SquadLabel(VisualElement root,int i)=>PanelPosition(root,groups[i].position+Vector3.up*1.9f);
        public Vector2 GoalLabel(VisualElement root,int i)=>PanelPosition(root,goals[i].position+Vector3.up*.7f);
        public bool IsMoving(int i)=>goals[i].gameObject.activeSelf;
        public void Tap(VisualElement field,Vector2 pos,BannerBattle battle){if(battle.Paused||battle.Outcome!=BattleOutcome.InPlay)return;
            float closest=29;int picked=-1;for(int i=0;i<3;i++){if(!battle.Units[i].Active)continue;float dist=Vector2.Distance(pos,PanelPosition(field,groups[i].position+Vector3.up*.7f));if(dist<closest){picked=i;closest=dist;}}
            if(picked>=0){battle.Select(picked);return;}var b=field.panel.visualTree.worldBound;var ray=camera.ViewportPointToRay(new Vector3((pos.x-b.xMin)/b.width,1-(pos.y-b.yMin)/b.height,0));
            // The practice ground is level inside the rocky shoulders.
            if(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float t)){var p=ray.GetPoint(t);battle.Order(.5f+(p.x-CenterX)/Width,.5f-(p.z-CenterZ)/Depth);}
        }
        public void Update(BannerBattle battle,float dt){camera.orthographicSize=Mathf.Max(6.9f,11.8f/Mathf.Max(.5f,camera.aspect));
            for(int i=0;i<groups.Length;i++){var u=battle.Units[i];var group=groups[i];group.gameObject.SetActive(u.Active);bool active=battle.Outcome==BattleOutcome.InPlay;var pos=World(u.X,u.Y);var goal=World(u.GoalX,u.GoalY);var d=goal-pos;d.y=0;bool moving=d.sqrMagnitude>.004f;
                group.position=pos;if(moving&&!battle.Paused&&active)group.rotation=Quaternion.RotateTowards(group.rotation,Quaternion.LookRotation(d),300*dt);
                rings[i].gameObject.SetActive(active&&i==battle.Selected&&u.Active);if(i<3){goals[i].position=goal;goals[i].gameObject.SetActive(active&&u.Active&&moving);}
                float pose=active&&moving?battle.Elapsed:-1;
                for(int j=0;j<3;j++)if(riders[i,j]!=null){ValleyArt.Play(riders[i,j],active&&moving?"Gallop":"Idle",i*3+j);riders[i,j].speed=battle.Paused?0:1;}
                if(!u.Active||lastPose[i]==pose)continue;
                lastPose[i]=pose;
                for(int j=0;j<3;j++){for(int k=0;k<4;k++)if(legs[i,j,k]!=null)legs[i,j,k].localRotation=Quaternion.Euler(pose>=0?20*Mathf.Sin(pose*10+j+(k==0||k==3?0:Mathf.PI)):0,0,0);}
            }
        }
        public void Dispose(){art.Dispose();foreach(var mesh in owned)Object.Destroy(mesh);if(world!=null){world.SetActive(false);Object.Destroy(world);}}
    }
}
