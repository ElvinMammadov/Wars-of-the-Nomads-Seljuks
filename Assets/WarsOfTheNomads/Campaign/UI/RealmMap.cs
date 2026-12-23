using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WarsOfTheNomads
{
    internal sealed class MapPlace
    {
        public readonly string Name,Trade; public readonly float Lon,Lat; public readonly int Stock,Region; public readonly bool IsCamp,Major;
        public MapPlace(string name,string trade,float lon,float lat,int stock,bool camp=false,int region=-1,bool major=true){Name=name;Trade=trade;Lon=lon;Lat=lat;Stock=stock;IsCamp=camp;Region=region;Major=major;}
    }
    internal sealed class RealmMap
    {
        // The camp stands on the Nasa–Farava frontier north of the Kopet Dagh; every other place is a region's city, at the modern
        // coordinates of the medieval site, rounded. Markers are enlarged for touch, and minor cities shrink until you zoom in.
        const float Reach=3.5f, MinorPinDistance=7.5f, MinorLabelDistance=6f, Squeeze=.804f;
        readonly MapPlace[] sites; readonly int[] order; readonly Vector2[] spot; readonly System.Collections.Generic.List<(Vector2 at,Vector2 half)> placed=new System.Collections.Generic.List<(Vector2,Vector2)>(); readonly System.Collections.Generic.List<(Vector2 at,Vector2 half)> blocks=new System.Collections.Generic.List<(Vector2,Vector2)>();
        static Realm[] Realms=>Realms1035.All;
        const float FocusDistance=6f;
        readonly VisualElement leaderCard; readonly Label leaderName,leaderTitle; readonly ScrollView leaderFacts;
        readonly RealmTerrain terrain; readonly MapSettlements settlements; readonly MapLeaders leaders; readonly Label[] realmLabels=new Label[Realms1035.All.Length]; readonly float[] labelLon=new float[Realms1035.All.Length],labelLat=new float[Realms1035.All.Length];
        readonly int[] owners=new int[Realms1035.Regions.Length]; int[] drawn;
        float campLon=55.9f,campLat=39.0f;
        int drag=-1; bool dragging; Vector2 dragFrom;
        readonly CampTurn turn; readonly Action<MapPlace> visit,contest; readonly VisualElement root,board,bar,body,scrim;readonly Label heading,owner,economy,date,treasury;readonly Button[] pins;readonly Label[] captions;readonly Button inspect,accounts,campOrders,contestRegion,close;int selected;
        public RealmMap(VisualElement parent,CampTurn model,Action<MapPlace> visit,Action orders,Action<MapPlace> contest){turn=model;this.visit=visit;this.contest=contest;
            var list=new System.Collections.Generic.List<MapPlace>{new MapPlace("Seljuk camp","Herding",campLon,campLat,0,true)};
            for(int r=0;r<Realms1035.Regions.Length;r++){var g=Realms1035.Regions[r];if(g.IsCity)list.Add(new MapPlace(g.Name,g.Trade,g.Lon,g.Lat,g.Stock,false,r,g.Major));}
            sites=list.ToArray();pins=new Button[sites.Length];captions=new Label[sites.Length];spot=new Vector2[sites.Length];
            // Most important first: the camp, the long-standing sites, realm capitals, then the rest. Crowded views keep the first.
            int Rank(int i)=>i==0?0:sites[i].Major&&sites[i].Trade!="Local markets"?1:sites[i].Major?2:3;
            order=new int[sites.Length];for(int i=0;i<order.Length;i++)order[i]=i;Array.Sort(order,(a,b)=>Rank(a)!=Rank(b)?Rank(a).CompareTo(Rank(b)):a.CompareTo(b));
            root=new VisualElement();root.AddToClassList("atlas");root.styleSheets.Add(Resources.Load<StyleSheet>("RealmMap"));parent.Add(root);
            // The land fills the whole screen, under the notch; only the small bar respects the safe area.
            body=Box(root,"atlas-body");board=Box(body,"atlas-land");
            ReadOwners();terrain=new RealmTerrain(Realms1035.All,Realms1035.Regions,owners);drawn=(int[])owners.Clone();
            // Drag the land to pan; pinch, the wheel or the bar buttons zoom. Pins keep their own tap and hold.
            board.RegisterCallback<PointerDownEvent>(e=>{if(e.target!=board||drag!=-1)return;drag=e.pointerId;dragFrom=e.position;dragging=false;board.CapturePointer(drag);});
            board.RegisterCallback<PointerMoveEvent>(e=>{if(e.pointerId!=drag||Input.touchCount>1)return;Vector2 now=e.position;if(!dragging&&(now-dragFrom).magnitude<7)return;dragging=true;terrain.Pan(board,dragFrom,now);dragFrom=now;Reposition();});
            board.RegisterCallback<PointerUpEvent>(e=>{if(e.pointerId!=drag)return;board.ReleasePointer(drag);drag=-1;if(!dragging&&leaders!=null)leaders.Deselect();});
            board.RegisterCallback<PointerCaptureOutEvent>(e=>{if(e.pointerId==drag)drag=-1;});board.RegisterCallback<PointerCancelEvent>(e=>{if(e.pointerId==drag)drag=-1;});
            board.RegisterCallback<WheelEvent>(e=>{terrain.Zoom(1+Mathf.Clamp(e.delta.y,-3,3)*.05f);Reposition();});board.RegisterCallback<GeometryChangedEvent>(e=>terrain.Moved=true);
            bar=Box(root,"atlas-bar");date=Text(bar,"","atlas-date");bar.Add(new Button(orders){text="Camp orders"});treasury=Text(bar,"","atlas-treasury");bar.Add(new Button(()=>{terrain.Zoom(1.25f);Reposition();}){text="−"});bar.Add(new Button(()=>{terrain.Zoom(.8f);Reposition();}){text="+"});
            for(int i=0;i<Realms.Length;i++){realmLabels[i]=Text(board,Realms[i].Name,"atlas-realm");realmLabels[i].pickingMode=PickingMode.Ignore;if(!Realms[i].Claimed)realmLabels[i].AddToClassList("atlas-waste");labelLon[i]=Realms[i].Lon;labelLat[i]=Realms[i].Lat;}
            for(int i=0;i<sites.Length;i++){int id=i;var s=sites[i];var b=new Button(()=>{if(pinInput(id))Select(id);}){tooltip=s.Name};pins[i]=b;BindPlace(b,id);Box(b,"stamp").pickingMode=PickingMode.Ignore;captions[i]=Text(b,s.Name,"atlas-caption");captions[i].pickingMode=PickingMode.Ignore;b.AddToClassList("atlas-pin");if(!s.Major)b.AddToClassList("atlas-minor");board.Add(b);}
            settlements=new MapSettlements(terrain,sites);
            leaders=new MapLeaders(terrain,board,Leaders1035.All,world=>board.WorldToLocal(terrain.PanelPoint(board,world)));
            // A tap on a leader selects them (a tap on a place then sends them there); a hold centres the map on them and opens their details.
            leaders.Tapped=i=>{if(scrim.style.display.value==DisplayStyle.None)leaders.Select(leaders.Selected==i?-1:i);};leaders.Held=OpenLeader;
            leaderCard=Box(root,"leader-card");leaderCard.style.display=DisplayStyle.None;leaderName=Text(leaderCard,"","atlas-title");leaderTitle=Text(leaderCard,"","atlas-owner");
            leaderFacts=new ScrollView(ScrollViewMode.Vertical);leaderFacts.AddToClassList("leader-facts");leaderCard.Add(leaderFacts);leaderCard.Add(new Button(CloseLeader){text="Close"});
            scrim=Box(root,"atlas-scrim");var card=new ScrollView(ScrollViewMode.Vertical);card.AddToClassList("place-menu");scrim.Add(card);heading=Text(card,"","atlas-title");owner=Text(card,"","atlas-owner");
            accounts=new Button(()=>{bool reveal=economy.style.display.value==DisplayStyle.None;economy.style.display=reveal?DisplayStyle.Flex:DisplayStyle.None;accounts.text=reveal?"Hide economy":"Check economy";});card.Add(accounts);
            economy=Text(card,"","atlas-economy");inspect=new Button(()=>{Dismiss();visit(sites[selected]);});card.Add(inspect);
            contestRegion=new Button(()=>{var place=sites[selected];if(!CanContest(place))return;Dismiss();contest(place);});card.Add(contestRegion);
            campOrders=new Button(()=>{Dismiss();orders();}){text="Give camp orders"};card.Add(campOrders);
            close=new Button(Dismiss){text="Back to map"};card.Add(close);
            scrim.RegisterCallback<PointerDownEvent>(e=>{if(e.target==scrim){Dismiss();e.StopPropagation();}});
            scrim.RegisterCallback<KeyDownEvent>(e=>{if(e.keyCode==KeyCode.Escape){Dismiss();e.StopPropagation();}});Show();}
        static VisualElement Box(VisualElement p,string c){var v=new VisualElement();v.AddToClassList(c);p.Add(v);return v;}
        static Label Text(VisualElement p,string s,string c){var l=new Label(s);l.AddToClassList(c);p.Add(l);return l;}
        public void Inset(float left,float top){bar.style.left=Length.Percent(left);bar.style.top=Length.Percent(top);}
        public void Show(){root.style.display=DisplayStyle.Flex;terrain.Show();UpdateCampPin();Recolour();Select(selected);Dismiss();}
        public void Hide(){root.style.display=DisplayStyle.None;terrain.Hide();}
        public void Dispose(){leaders.Dispose();settlements.Dispose();terrain.Dispose();}
        // Which realm holds each region now: the following for taken ones, otherwise the realm of 1035.
        void ReadOwners(){for(int r=0;r<owners.Length;r++){var g=Realms1035.Regions[r];owners[r]=turn.Holds(g.Name)?Realms1035.Seljuk:g.Realm;}}
        // Repaints borders only when something changed hands, and moves each realm's label to its remaining land.
        void Recolour(){
            ReadOwners();bool changed=false;for(int r=0;r<owners.Length;r++)if(owners[r]!=drawn[r])changed=true;
            if(changed){terrain.SetOwners(owners);drawn=(int[])owners.Clone();}
            var count=new int[Realms.Length];var lon=new float[Realms.Length];var lat=new float[Realms.Length];
            for(int r=0;r<owners.Length;r++){count[owners[r]]++;lon[owners[r]]+=Realms1035.Regions[r].Lon;lat[owners[r]]+=Realms1035.Regions[r].Lat;}
            for(int i=0;i<Realms.Length;i++){
                if(i==Realms1035.Seljuk&&count[i]>0){labelLon[i]=lon[i]/count[i];labelLat[i]=lat[i]/count[i];}
                realmLabels[i].style.display=Realms[i].Claimed&&count[i]==0?DisplayStyle.None:DisplayStyle.Flex;
            }
            for(int i=1;i<sites.Length;i++){Color32 t=Realms[owners[sites[i].Region]].Edge;captions[i].style.borderBottomColor=(Color)t;captions[i].style.borderBottomWidth=3;}
            terrain.Moved=true;
        }
        // The camp's three sites are game places, set near Nasa: the pasture in the hills, the meadow on the plain, the market by the town.
        void UpdateCampPin(){var loc=turn.CampLocation;campLon=55.9f;campLat=39.0f;if(loc==Destination.UpperPasture){campLon=56.3f;campLat=38.35f;}if(loc==Destination.RiverMeadow){campLon=60.2f;campLat=38.7f;}if(loc==Destination.TownMarket){campLon=57.0f;campLat=38.8f;}terrain.Moved=true;}
        public void Tick(){
            if(root.style.display.value==DisplayStyle.None)return;
            if(leaders.Busy)terrain.Moved=true;
            if(Input.touchCount==2 && scrim.style.display.value==DisplayStyle.None){var a=Input.GetTouch(0);var b=Input.GetTouch(1);float now=(a.position-b.position).magnitude,old=(a.position-a.deltaPosition-b.position+b.deltaPosition).magnitude;if(now>10&&old>10)terrain.Zoom(old/now);}
            Reposition();
        }
        // Markers follow the camera in the same frame it moves: called from the gesture that moved it
        // and again late in the frame, so they never trail the land by a frame.
        void Reposition(){
            if(!terrain.Moved||board.panel==null||float.IsNaN(board.layout.width))return;terrain.Moved=false;
            void Put(VisualElement e,float lon,float lat){var p=ProjectLocal(lon,lat);e.style.left=p.x;e.style.top=p.y;}
            // Zoomed out, only the camp, the long-standing cities and realm capitals show, a little smaller; small cities arrive as you zoom in,
            // and any pin that would sit on a more important one stays hidden until there is room.
            float far=terrain.Distance;bool minors=far<MinorPinDistance,labels=far<MinorLabelDistance;float shrink=Mathf.Lerp(1f,.78f,Mathf.InverseLerp(7f,11f,far));
            placed.Clear();blocks.Clear();
            foreach(int i in order){
                var s=sites[i];bool minor=!s.Major;spot[i]=s.IsCamp?ProjectLocal(campLon,campLat):ProjectLocal(s.Lon,s.Lat);
                bool keep=i==0||i==selected;bool show=keep||!minor||minors;
                var half=minor?new Vector2(23,17):new Vector2(33,24)*shrink;
                if(show&&!keep)foreach(var other in placed)if(Mathf.Abs(spot[i].x-other.at.x)<half.x+other.half.x&&Mathf.Abs(spot[i].y-other.at.y)<half.y+other.half.y){show=false;break;}
                pins[i].style.display=show?DisplayStyle.Flex:DisplayStyle.None;if(!show)continue;
                placed.Add((spot[i],half));blocks.Add((spot[i]+new Vector2(0,-14),minor?new Vector2(30,24):new Vector2(40,34)*shrink));pins[i].style.left=spot[i].x;pins[i].style.top=spot[i].y;
                if(!minor)pins[i].style.scale=new Scale(new Vector3(shrink,shrink,1));else captions[i].style.display=labels?DisplayStyle.Flex:DisplayStyle.None;
            }
            for(int i=0;i<Realms.Length;i++)Put(realmLabels[i],labelLon[i],labelLat[i]);
            settlements.Place(i=>sites[i].IsCamp?(campLon,campLat):(sites[i].Lon,sites[i].Lat),i=>pins[i].style.display.value==DisplayStyle.Flex,far,shrink,selected);
            leaders.Place(Whereabouts,far,blocks);
        }
        // Where a leader stands: at a named city or the camp, or at their own point on the land.
        (bool,float,float) Whereabouts(Leader leader){
            if(leader.Place==null)return(true,leader.Lon,leader.Lat);
            foreach(var s in sites)if(s.Name==leader.Place)return s.IsCamp?(true,campLon,campLat):(true,s.Lon,s.Lat);
            return(false,0,0);
        }
        Vector2 ProjectLocal(float lon,float lat)=>board.WorldToLocal(terrain.PanelPoint(board,terrain.Place(lon,lat)));
        static float Units(float lonA,float latA,float lonB,float latB){float dx=(lonA-lonB)*Squeeze,dy=latA-latB;return Mathf.Sqrt(dx*dx+dy*dy);}
        // A region can be contested when it lies within a march of the camp or of land the following already holds.
        public bool InReach(MapPlace place){
            if(place.IsCamp)return false;
            if(Units(place.Lon,place.Lat,campLon,campLat)<=Reach)return true;
            for(int r=0;r<Realms1035.Regions.Length;r++){var g=Realms1035.Regions[r];if(g.IsCity&&turn.Holds(g.Name)&&Units(place.Lon,place.Lat,g.Lon,g.Lat)<=Reach)return true;}
            return false;
        }
        public bool CanContest(MapPlace place)=>turn.CanContest(place.Name,InReach(place));
        public bool BeginContest(MapPlace place)=>turn.BeginContest(place.Name,InReach(place));
        bool pinInput(int id)=>scrim.style.display.value==DisplayStyle.None && pins[id].enabledInHierarchy;
        void BindPlace(Button pin,int id){
            const int idle=-1;int active=idle;Vector2 down=default;IVisualElementScheduledItem timer=null;
            void Cancel(){timer?.Pause();active=idle;}
            pin.RegisterCallback<PointerDownEvent>(e=>{if(e.button!=0||active!=idle)return;active=e.pointerId;down=e.position;timer=pin.schedule.Execute(()=>{if(active!=idle && pin.enabledInHierarchy){Cancel();Open(id);}}).StartingIn(500);},TrickleDown.TrickleDown);
            pin.RegisterCallback<PointerMoveEvent>(e=>{if(e.pointerId==active && Vector2.Distance(down,e.position)>9)Cancel();});
            pin.RegisterCallback<PointerUpEvent>(e=>{if(e.pointerId!=active)return;Cancel();Choose(id);},TrickleDown.TrickleDown);
            pin.RegisterCallback<PointerCancelEvent>(e=>Cancel());pin.RegisterCallback<PointerCaptureOutEvent>(e=>Cancel());pin.RegisterCallback<PointerLeaveEvent>(e=>Cancel());pin.RegisterCallback<DetachFromPanelEvent>(e=>Cancel());
            pin.RegisterCallback<NavigationSubmitEvent>(e=>{Open(id);e.StopPropagation();},TrickleDown.TrickleDown);
        }
        // A tap on a place: with a leader selected they set off for it; either way the place is selected.
        void Choose(int id){
            int who=leaders.Selected;
            if(who>=0&&leaders.Focused<0){Leaders1035.All[who].Place=sites[id].Name;leaders.Deselect();terrain.Moved=true;}
            Select(id);
        }
        void OpenLeader(int i){
            if(scrim.style.display.value!=DisplayStyle.None)return;
            var leader=Leaders1035.All[i];leaders.Focus(i);
            leaderName.text=leader.Name;leaderTitle.text=leader.Title;leaderFacts.Clear();
            // One label for all facts: a label per line left wide gaps inside the scroll view.
            var facts=new System.Text.StringBuilder();foreach(var fact in leader.Facts)facts.Append("<color=#d9bb74><b>").Append(fact.label).Append("</b></color>\n").Append(fact.text).Append("\n\n");
            Text(leaderFacts,facts.ToString().TrimEnd(),"leader-fact-text");
            leaderCard.style.display=DisplayStyle.Flex;terrain.Focus(leaders.Standing(i,FocusDistance),FocusDistance);
        }
        void CloseLeader(){leaders.Unfocus();leaderCard.style.display=DisplayStyle.None;}
        void Open(int id){Select(id);bar.SetEnabled(false);body.SetEnabled(false);economy.style.display=DisplayStyle.None;bool owned=sites[id].IsCamp||turn.TryGetHolding(sites[id].Name,out _);accounts.style.display=owned?DisplayStyle.Flex:DisplayStyle.None;accounts.text="Check economy";campOrders.style.display=sites[id].IsCamp?DisplayStyle.Flex:DisplayStyle.None;scrim.style.display=DisplayStyle.Flex;if(owned)accounts.Focus();else inspect.Focus();}
        void Dismiss(){bar.SetEnabled(true);body.SetEnabled(true);scrim.style.display=DisplayStyle.None;pins[selected].Focus();}
        string ContestLabel(MapPlace s){
            if(!InReach(s))return "Out of reach · take a nearby region first";
            if(turn.ContestedThisSeason)return "One march a season";
            if(turn.MountedSquads<=0)return "No mounted squads";
            if(turn.Stores.Grain<CampTurn.ContestGrain)return $"Need {CampTurn.ContestGrain} grain to march";
            if(turn.Complete||turn.Busy)return "Not now";
            return $"Contest this region · {CampTurn.ContestGrain} grain";
        }
        void Select(int i){selected=i;terrain.Moved=true;var s=sites[i];for(int j=0;j<pins.Length;j++)pins[j].EnableInClassList("atlas-active",i==j);date.text=turn.Complete?"Year complete":turn.Current+" 1035";treasury.text=$"Each season  +{turn.YurtDinars} dinars  ·  +{turn.YurtHerd} herd";bool held=turn.TryGetHolding(s.Name,out var balance);heading.text=s.Name;
            bool mine=s.IsCamp||turn.Holds(s.Name);
            owner.text=mine?"Your land · Seljuk following":Realms[owners[s.Region]].Title+" · "+s.Trade;
            inspect.text=s.IsCamp?"Visit yurts in 3D":"Visit city in 3D";
            contestRegion.style.display=mine?DisplayStyle.None:DisplayStyle.Flex;if(!mine){contestRegion.text=ContestLabel(s);contestRegion.SetEnabled(CanContest(s));}
            if(s.IsCamp){var loc=turn.CampLocation;
                economy.text=$"Household economy\nGrain stores: {turn.Stores.Grain}\nDinars: {turn.Dinars}\nHerd condition: {turn.Stores.Herd}\nMounted squads: {turn.MountedSquads}\nRegions held: {turn.RegionsHeld}\n\nLocation: {(loc.HasValue?turn.Describe(loc.Value).Name:"Nasa frontier")}";}
            else economy.text=held?$"{s.Trade}\nGrain stores: {balance.grain}\nDinars: {balance.dinars}":string.Empty;}
    }
}
