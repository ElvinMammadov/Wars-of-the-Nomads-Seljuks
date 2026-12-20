using System.Collections.Generic;
using UnityEngine;

namespace WarsOfTheNomads
{
    internal sealed class ValleyArt
    {
        public static readonly Vector3[] Homes={new Vector3(-5,0,1),new Vector3(-8,0,4),new Vector3(-3,0,5)};
        public static readonly Vector3 Tether=new Vector3(1,0,1);
        readonly Transform root; readonly List<Mesh> owned=new List<Mesh>(); readonly Material mat;
        readonly Transform[] mounts=new Transform[5], bodies=new Transform[5]; readonly Transform[,] legs=new Transform[5,4];
        readonly Vector3[] slots={new Vector3(0,0,1.5f),new Vector3(-1,0,0),new Vector3(1,0,0),new Vector3(-1,0,-1.6f),new Vector3(1,0,-1.6f)};
        public readonly Transform Group, Marker, Selection;
        public ValleyArt(Transform parent, bool includeHouseholds = true){root=parent;mat=new Material(Resources.Load<Shader>("ValleyPaint"));
            if(includeHouseholds){var land=new ValleyMesh();BuildLand(land);land.Bake(root,"Valley and households",mat,owned);}
            Group=Node(root,"Mounted formation");Group.position=new Vector3(0,0,-3); for(int i=0;i<5;i++){mounts[i]=Node(Group,"Mounted rider");mounts[i].localPosition=slots[i];BuildRider(i);}
            var ring=new ValleyMesh();for(int i=0;i<24;i++){float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;Vector3 p=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),q=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));ring.Quad(p*2.55f,q*2.55f,q*2.42f,p*2.42f,0xffdf7b);}Selection=ring.Bake(Group,"Selected riders",mat,owned);Selection.localPosition=Vector3.up*.05f;Selection.gameObject.SetActive(false);
            var pin=new ValleyMesh();pin.Ring(Vector3.zero,.36f,.36f,.2f,.09f,0xffdd76,6);pin.Box(Vector3.zero,new Vector3(.06f,.8f,.06f),0x6c5040);pin.Triangle(new Vector3(0,.82f,0),new Vector3(.46f,.71f,0),new Vector3(0,.59f,0),0xe5a74d);Marker=pin.Bake(root,"Destination",mat,owned);Marker.gameObject.SetActive(false);
        }
        static Transform Node(Transform p,string n){var t=new GameObject(n).transform;t.SetParent(p,false);return t;}
        void BuildLand(ValleyMesh m){var rng=new System.Random(1035);float Rand(float a,float b)=>(float)(a+(b-a)*rng.NextDouble());
            KhorasanGround.Draw(m);
            foreach(var p in Homes){m.Ring(p,1.45f,1.45f,1,1.25f,0xe9dfbf,16);m.Ring(p+Vector3.up*1.25f,1.57f,1.57f,.29f,.79f,0xf6ebcd,16);m.Ring(p+Vector3.up*2.04f,.44f,.44f,.82f,.09f,0x705b48,16);
                foreach(float y in new[]{.26f,.95f,1.16f})m.Ring(p+Vector3.up*y,1.465f,1.465f,1,.065f,0x915841,16);
                m.Box(p+new Vector3(0,0,-1.43f),new Vector3(.65f,1.07f,.12f),0x664d3e);m.Box(p+new Vector3(.12f,0,-1.51f),new Vector3(.30f,.95f,.05f),0xbb885b);}
            foreach(float x in new[]{-.8f,2.8f})m.Box(new Vector3(x,0,1),new Vector3(.15f,1.1f,.15f),0x644632);m.Box(new Vector3(1,.78f,1),new Vector3(3.7f,.12f,.1f),0x89694b);
            for(int i=0;i<9;i++){var p=new Vector3(Rand(2,4.8f),0,Rand(3,7));m.Solid(p+Vector3.up*.18f,new Vector3(.53f,.44f,.73f),0xe4ddbe);m.Solid(p+new Vector3(0,.29f,-.36f),new Vector3(.27f,.28f,.30f),0x584e42);foreach(float x in new[]{-.15f,.15f})foreach(float z in new[]{-.19f,.19f})m.Box(p+new Vector3(x,0,z),new Vector3(.08f,.25f,.08f),0x605549);}
            for(int i=0;i<6;i++){float a=i*Mathf.PI/3;m.Solid(new Vector3(-4+.45f*Mathf.Cos(a),0,-1+.45f*Mathf.Sin(a)),Vector3.one*.32f,0x766e5d);}m.Ring(new Vector3(-4,.05f,-1),.27f,.27f,.05f,.55f,0xf4aa5c,7);
        }
        // The three archers are the exported Blender model when it is present; retainers stay code-built.
        static GameObject archerModel; static bool archerLoaded;
        readonly Animator[] archers=new Animator[5];
        static GameObject ArcherModel(){if(!archerLoaded){archerLoaded=true;archerModel=Resources.Load<GameObject>("HorseArcher");}return archerModel;}
        // Cross-fades to a named clip once; seed staggers the start so squads do not move in lockstep.
        internal static void Play(Animator a,string state,int seed){if(a.GetCurrentAnimatorStateInfo(0).IsName(state)||a.GetNextAnimatorStateInfo(0).IsName(state))return;a.CrossFadeInFixedTime(state,.2f,0,(seed*.37f)%.8f);}
        void BuildRider(int i){if(i<3&&ArcherModel()!=null){archers[i]=Object.Instantiate(archerModel,mounts[i],false).GetComponent<Animator>();return;}uint coat=(uint)(i%2==0?0x885638:0x695041);var b=new ValleyMesh();b.Solid(new Vector3(0,.67f,0),new Vector3(.60f,.55f,1.38f),coat);b.Solid(new Vector3(0,1,.47f),new Vector3(.37f,.58f,.48f),coat,.2f);b.Solid(new Vector3(0,1.42f,.77f),new Vector3(.30f,.30f,.55f),coat);foreach(float x in new[]{-.1f,.1f})b.Ring(new Vector3(x,1.68f,.69f),.066f,.065f,0,.16f,coat,4);b.Solid(new Vector3(0,.55f,-.68f),new Vector3(.21f,.45f,.23f),0x433b31);b.Box(new Vector3(0,1.12f,-.08f),new Vector3(.65f,.13f,.57f),0xbd8053);
            // Saddle cloth, mane, cheek straps and muzzle give the mounts a readable profile.
            b.Ring(new Vector3(0,1.075f,-.08f),.34f,.43f,.93f,.08f,i%2==0?0x984e3au:0x455973u);b.Ring(new Vector3(0,1.10f,-.08f),.343f,.435f,1,.022f,0xdbbd7f);
            b.Stroke(new Vector3(0,1.24f,.23f),new Vector3(0,1.65f,.63f),.077f,0x4c3b30);
            foreach(float side in new[]{-1f,1f}){b.Stroke(new Vector3(side*.14f,1.64f,.72f),new Vector3(side*.12f,1.52f,.98f),.023f,0xc59968);b.Stroke(new Vector3(side*.12f,1.52f,.98f),new Vector3(side*.24f,1.42f,.24f),.014f,0x554234);b.Solid(new Vector3(side*.14f,1.61f,.79f),new Vector3(.048f,.045f,.05f),0x342e2a);}
            RiderDress.Draw(b,i);bodies[i]=b.Bake(mounts[i],i<3?"Mounted archer":"Mounted retainer",mat,owned);
            for(int j=0;j<4;j++){var l=new ValleyMesh();l.Box(new Vector3(0,-.62f,0),new Vector3(.12f,.65f,.14f),coat);l.Box(new Vector3(0,-.70f,.03f),new Vector3(.13f,.12f,.19f),0x453f34);legs[i,j]=l.Bake(mounts[i],"Leg",mat,owned);legs[i,j].localPosition=new Vector3(j%2==0?-.19f:.19f,.72f,j<2?.39f:-.42f);}
        }
        // Clones share the camp's meshes and material; the field owns the transforms only.
        public Transform CopyMount(int index, Transform parent){return Object.Instantiate(mounts[index],parent,false);}
        public Material Paint => mat;
        public void GroundRiders(){for(int i=0;i<mounts.Length;i++){var p=mounts[i].position;p.y=KhorasanGround.Height(p.x,p.z);mounts[i].position=p;}}
        public void Animate(float cycle,bool moving){for(int i=0;i<5;i++){if(archers[i]!=null){Play(archers[i],moving?"Gallop":"Idle",i);continue;}float phase=cycle+i*.78f;bodies[i].localPosition=Vector3.up*(moving?.035f*Mathf.Abs(Mathf.Sin(phase)):0);for(int j=0;j<4;j++)legs[i,j].localRotation=Quaternion.Euler(moving?22*Mathf.Sin(phase+(j==0||j==3?0:Mathf.PI)):0,0,0);}}
        public void Dispose(){foreach(var mesh in owned)Object.Destroy(mesh);Object.Destroy(mat);}
    }
}
