using System;

namespace WarsOfTheNomads
{
    public enum Destination { UpperPasture, RiverMeadow, TownMarket }
    public enum PastureClaim { Unseen, Offered, InBattle, Paid, Yielded, Won, Lost }
    public enum Season { Spring, Summer, Autumn, Winter }
    public enum RaidState { Ready, InBattle, Done }
    public enum Yurt { FeltWorkshop, Herders, GrainStore, Warriors }

    public sealed class YurtPlan
    {
        public readonly string Name, Effect;
        public readonly int Grain, Dinars;
        public YurtPlan(string name, string effect, int grain, int dinars) { Name = name; Effect = effect; Grain = grain; Dinars = dinars; }
    }

    public readonly struct Supplies
    {
        public readonly int Grain, Herd;
        public Supplies(int grain, int herd) { Grain = grain; Herd = herd; }
    }

    // Seasonal yields before travel. Prototype values, not historical prices.
    public sealed class Site
    {
        public readonly string Name, Note;
        public readonly int GrainChange, HerdChange;
        public Site(string name, string note, int grain, int herd)
        { Name = name; Note = note; GrainChange = grain; HerdChange = herd; }
    }

    // Captured before the calendar advances: next season may have different site yields.
    public sealed class TurnReceipt
    {
        public readonly Season Season;
        public readonly Site Site;
        public readonly Supplies Before, After;
        public readonly int Travel, Shortfall, Dinars;
        public TurnReceipt(Season season, Site site, Supplies before, Supplies after, int travel, int shortfall, int dinars)
        { Season = season; Site = site; Before = before; After = after; Travel = travel; Shortfall = shortfall; Dinars = dinars; }
    }

    public sealed class CampTurn
    {
        static readonly Site[] Spring = {
            new Site("Upper pasture", "The longer climb costs grain but brings the flock to fresh grass.", -2, 3),
            new Site("River meadow", "Stay close to water. The short journey uses fewer stores.", -1, 2),
            new Site("Town market", "Trade part of the flock for grain to put into storage.", 4, -1)
        };
        static readonly Site[] Summer = {
            new Site("Upper pasture", "Summer grass improves the herd by 4, using 2 grain.", -2, 4),
            new Site("River meadow", "Water and grazing improve the herd by 2 without using grain.", 0, 2),
            new Site("Town market", "Sell livestock for 3 grain at a cost of 1 herd condition.", 3, -1)
        };
        static readonly Site[] Autumn = {
            new Site("Upper pasture", "Late grazing improves herd condition by 2.", 0, 2),
            new Site("River meadow", "Gather 2 grain at the river harvest.", 2, 0),
            new Site("Town market", "Trade 1 herd condition for 5 grain before winter.", 5, -1)
        };
        static readonly Site[] Winter = {
            new Site("Upper pasture", "Shelter the flock. Rations come from your stores.", 0, 0),
            new Site("River meadow", "Gather 1 grain from the river settlement.", 1, 0),
            new Site("Town market", "Trade 1 herd condition for 3 grain before rations.", 3, -1)
        };
        static readonly Site[][] Seasons = { Spring, Summer, Autumn, Winter };
        public const int WinterRations = 6;
        public TurnReceipt LastTurn { get; private set; }
        public Season Current { get; private set; } = Season.Spring;
        public bool Complete { get; private set; }
        public Supplies Stores { get; private set; } = new Supplies(6, 5);
        public Destination? Order { get; private set; }
        public Destination? CampLocation { get; private set; }
        // Private local accounts, separate from the mobile household. Grazing access
        // does not grant a land account. City governance can register one on acquisition.
        readonly System.Collections.Generic.Dictionary<string,(int grain,int dinars)> holdings = new System.Collections.Generic.Dictionary<string,(int,int)>();
        public int Dinars { get; private set; }
        // Camp yurts work on their own at the end of every season. Building is instant and
        // spends no season, but the camp raises only one yurt per season. Prototype values.
        static readonly YurtPlan[] Plans = {
            new YurtPlan("Felt workshop", "+2 dinars every season", 3, 0),
            new YurtPlan("Herders' yurt", "+1 herd every season except winter", 2, 0),
            new YurtPlan("Grain store", "Winter rations 6 → 4 grain", 0, 2),
            new YurtPlan("Warriors' yurt", "Raise riders to replace lost squads", 0, 3)
        };
        readonly bool[] raised = new bool[Plans.Length];
        bool raisedThisSeason;
        public const int RecruitDinars = 3, RecruitGrain = 1;
        public static YurtPlan Plan(Yurt yurt) => Plans[(int)yurt];
        public bool Has(Yurt yurt) => Enum.IsDefined(typeof(Yurt), yurt) && raised[(int)yurt];
        public bool RaisedThisSeason => raisedThisSeason;
        public int Rations => Has(Yurt.GrainStore) ? WinterRations - 2 : WinterRations;
        public int YurtDinars => Has(Yurt.FeltWorkshop) ? 2 : 0;
        public int YurtHerd => Has(Yurt.Herders) && Current != Season.Winter ? 1 : 0;
        public bool CanRaise(Yurt yurt) => Enum.IsDefined(typeof(Yurt), yurt) && !Complete && !Busy && !raisedThisSeason && !raised[(int)yurt]
            && Stores.Grain >= Plan(yurt).Grain && Dinars >= Plan(yurt).Dinars;
        public bool Raise(Yurt yurt)
        {
            if (!CanRaise(yurt)) return false;
            Stores = new Supplies(Stores.Grain - Plan(yurt).Grain, Stores.Herd); Dinars -= Plan(yurt).Dinars;
            raised[(int)yurt] = raisedThisSeason = true; return true;
        }
        // The field musters at most a full side, so the camp cannot hold more squads than that.
        public bool CanRecruit => !Complete && !Busy && Has(Yurt.Warriors) && MountedSquads < BannerBattle.PerSide && Dinars >= RecruitDinars && Stores.Grain >= RecruitGrain;
        public bool Recruit()
        {
            if (!CanRecruit) return false;
            Dinars -= RecruitDinars; Stores = new Supplies(Stores.Grain - RecruitGrain, Stores.Herd); MountedSquads++; return true;
        }
        // One caravan raid a year, in the riding seasons. Victory brings plunder; win or
        // lose, the town shuts its market for the rest of this season and the next.
        public const int RaidGrain = 4, RaidDinars = 3, RaidShutSeasons = 2;
        public RaidState Raid { get; private set; }
        int marketShut;
        public bool MarketOpen => marketShut == 0;
        public bool Busy => ClaimPending || Raid == RaidState.InBattle || Contesting != null;
        public bool CanRaid => !Complete && !Busy && Raid == RaidState.Ready && MountedSquads > 0 && (Current == Season.Summer || Current == Season.Autumn);
        public bool BeginRaid()
        {
            if (!CanRaid) return false;
            Raid = RaidState.InBattle; return true;
        }
        // The field always musters a full side, so survivors are capped by the squads the camp still has.
        public bool FinishRaid(BattleOutcome result, int survivors)
        {
            if (Raid != RaidState.InBattle || result == BattleOutcome.InPlay || !Enum.IsDefined(typeof(BattleOutcome), result) || survivors < 0 || survivors > BannerBattle.PerSide) return false;
            MountedSquads = Math.Min(MountedSquads, survivors);
            if (result == BattleOutcome.Victory) { Stores = new Supplies(Stores.Grain + RaidGrain, Stores.Herd); Dinars += RaidDinars; }
            marketShut = RaidShutSeasons; Raid = RaidState.Done;
            if (Order == Destination.TownMarket) Order = null;
            return true;
        }
        // Regions of the map. The camp may contest one in reach by supplying a march and winning a field battle; a taken
        // region joins the following with an empty local account. One march a season; the supplies are spent either way.
        public const int ContestGrain = 2;
        readonly System.Collections.Generic.HashSet<string> captured = new System.Collections.Generic.HashSet<string>();
        bool contestedThisSeason;
        public string Contesting { get; private set; }
        public int RegionsHeld => captured.Count;
        public bool Holds(string region) => region != null && captured.Contains(region);
        public bool ContestedThisSeason => contestedThisSeason;
        public bool CanContest(string region, bool inReach) => !string.IsNullOrWhiteSpace(region) && inReach && !captured.Contains(region)
            && !Complete && !Busy && !contestedThisSeason && MountedSquads > 0 && Stores.Grain >= ContestGrain;
        public bool BeginContest(string region, bool inReach)
        {
            if (!CanContest(region, inReach)) return false;
            Stores = new Supplies(Stores.Grain - ContestGrain, Stores.Herd); Contesting = region; return true;
        }
        public bool FinishContest(BattleOutcome result, int survivors)
        {
            if (Contesting == null || result == BattleOutcome.InPlay || !Enum.IsDefined(typeof(BattleOutcome), result) || survivors < 0 || survivors > BannerBattle.PerSide) return false;
            MountedSquads = Math.Min(MountedSquads, survivors);
            if (result == BattleOutcome.Victory) { captured.Add(Contesting); holdings[Contesting] = (0, 0); }
            contestedThisSeason = true; Contesting = null; return true;
        }
        public bool TryGetHolding(string place,out (int grain,int dinars) balance) => holdings.TryGetValue(place,out balance);
        public void RecordHolding(string place,int grain,int dinars){if(string.IsNullOrWhiteSpace(place)||grain<0||dinars<0)throw new ArgumentException("Invalid holding");holdings[place]=(grain,dinars);}
        public const int GrazingFee = 5;
        public PastureClaim Claim { get; private set; }
        public int MountedSquads { get; private set; } = BannerBattle.PerSide;
        public bool ClaimPending => Claim == PastureClaim.Offered || Claim == PastureClaim.InBattle;
        public bool UpperOpen => Claim != PastureClaim.Yielded && Claim != PastureClaim.Lost;
        public bool PayForAccess(){
            if(Claim != PastureClaim.Offered || Stores.Grain < GrazingFee) return false;
            Stores = new Supplies(Stores.Grain-GrazingFee, Stores.Herd); Claim=PastureClaim.Paid; return true;
        }
        public bool YieldPasture(){if(Claim != PastureClaim.Offered)return false; Claim=PastureClaim.Yielded; return true;}
        // The campaign remains frozen in memory until the matching battle result returns.
        public (Season season, Destination? camp, Supplies stores, int squads)? BeforeBattle { get; private set; }
        public bool BeginClaimBattle(){
            if(Claim != PastureClaim.Offered)return false;
            BeforeBattle=(Current,CampLocation,Stores,MountedSquads); Claim=PastureClaim.InBattle;return true;
        }
        public bool FinishClaimBattle(BattleOutcome result,int survivors){
            if(Claim!=PastureClaim.InBattle || !BeforeBattle.HasValue || result==BattleOutcome.InPlay || !Enum.IsDefined(typeof(BattleOutcome),result) || survivors<0 || survivors>BeforeBattle.Value.squads)return false;
            MountedSquads=survivors; Claim=result==BattleOutcome.Victory?PastureClaim.Won:PastureClaim.Lost;BeforeBattle=null;return true;
        }
        public Site Describe(Destination site) => Seasons[(int)Current][(int)site];
        public int TravelGrain(Destination site) => Current != Season.Spring && site != CampLocation ? 1 : 0;
        public void Select(Destination site)
        {
            if (!Complete && !Busy && (site!=Destination.UpperPasture || UpperOpen) && (site!=Destination.TownMarket || MarketOpen) && Enum.IsDefined(typeof(Destination), site)) Order = site;
        }
        public Supplies Preview() => Preview(out _);
        public Supplies Preview(out int shortfall)
        {
            shortfall = 0;
            if (!Order.HasValue) return Stores;
            var site = Order.Value;
            var rule = Describe(site);
            int grain = Stores.Grain + rule.GrainChange - TravelGrain(site);
            if (Current == Season.Winter) {
                grain -= Rations;
                shortfall = Math.Max(0, -grain);
            }
            return new Supplies(Math.Max(0, grain), Math.Max(0, Stores.Herd + rule.HerdChange + YurtHerd - shortfall));
        }
        public bool EndSeason()
        {
            if (Complete || Busy || !Order.HasValue) return false;
            var site = Order.Value;
            var after = Preview(out int shortfall);
            int dinars = YurtDinars;
            LastTurn = new TurnReceipt(Current, Describe(site), Stores, after, TravelGrain(site), shortfall, dinars);
            Stores = after; Dinars += dinars;
            if (marketShut > 0) marketShut--;
            raisedThisSeason = false; contestedThisSeason = false;
            CampLocation = Order; Order = null;
            if (Current == Season.Winter) Complete = true;
            else { Current++; if(Current==Season.Summer && Claim==PastureClaim.Unseen) Claim=PastureClaim.Offered; }
            return true;
        }
    }
}
