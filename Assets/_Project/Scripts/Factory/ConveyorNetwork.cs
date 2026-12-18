using System;
using System.Collections.Generic;
using System.IO;

// One moving unit per tile, one writer per simulation step. No scene objects or physics here.
public sealed class ConveyorNetwork
{
    public interface IPorts
    {
        bool HasOutput(string key,string filter);
        string Take(string key,string filter);
        bool Accept(string key, string item, bool commit);
    }

    [Serializable]
    public sealed class Tile
    {
        public int x, y, direction, turn, paid;
        public string source, destination, item, filter;
        [NonSerialized] public bool stalled;
        public int quantity, fromX, fromY;
        public float cooldown, progress;
        public TierRules.State rank=new TierRules.State();
        [NonSerialized] internal bool tick;
        [NonSerialized] internal bool occupied;
        public int Entry => (direction - turn + 4) % 4;
        public Tile Copy()
        {
            var copy=(Tile)MemberwiseClone();
            copy.rank=new TierRules.State{index=rank.index,payments=rank.payments,stats=rank.stats};
            return copy;
        }
    }

    [Serializable]
    public sealed class Buffer
    {
        public string key, item;
        public int amount;
    }

    [Serializable]
    public sealed class State
    {
        public bool localClocks;
        public float phase;
        public long delivered;
        public List<Tile> tiles = new List<Tile>();
        public List<Buffer> inputs = new List<Buffer>();
    }

    public static readonly int[] DX = { 1, 0, -1, 0 };
    public static readonly int[] DY = { 0, 1, 0, -1 };
    readonly Dictionary<(int,int), Tile> index = new Dictionary<(int,int), Tile>();
    readonly List<Tile> tiles = new List<Tile>();
    readonly IPorts ports;
    float phase;
    public float Phase => phase;
    public long Delivered { get; private set; }
    public IReadOnlyList<Tile> Tiles => tiles;
    public ConveyorNetwork(IPorts ports) { this.ports = ports; }
    public Tile At(int x,int y) => index.TryGetValue((x,y),out var t) ? t : null;

    public bool Add(Tile t)
    {
        if (!index.TryAdd((t.x,t.y),t)) return false;
        tiles.Add(t);
        return true;
    }

    public bool Remove(Tile t, Inventory inventory)
    {
        if (t==null || At(t.x,t.y)!=t || t.paid<0 || t.quantity<0 || t.quantity>1)return false;
        var returns=new Dictionary<string,int>();
        if(t.paid>0)returns["scrap"]=t.paid;
        t.rank.Refund(returns);
        if(t.quantity>0)
        {
            if(string.IsNullOrEmpty(t.item))return false;
            returns.TryGetValue(t.item,out int n);
            if(n==int.MaxValue)return false;
            returns[t.item]=n+1;
        }
        return inventory.TryBuildExchange(new Dictionary<string,int>(),returns,()=>{
            if(At(t.x,t.y)!=t)return false;
            index.Remove((t.x,t.y));
            tiles.Remove(t);
            return true;
        });
    }

    Tile Next(Tile t)
    {
        var next = At(t.x + DX[t.direction], t.y + DY[t.direction]);
        return next != null && next.Entry == t.direction && string.IsNullOrEmpty(next.source) ? next : null;
    }

    // Preserve cargo, direction and transit progress while removing stale endpoint metadata.
    public void DisconnectInvalid(string id, Func<Tile,bool> reachable, Action<Tile> redraw)
    {
        if (string.IsNullOrEmpty(id)) return;
        foreach (var t in tiles)
        {
            if ((t.source!=id && t.destination!=id) || reachable(t)) continue;
            t.source=t.destination=t.filter=null;
            redraw(t);
        }
    }

    public float ActivePower {get;private set;}
    public int ActiveTiles(float basePower=.5f)
    {
        int count = 0;
        double draw=0;
        void Active(Tile t){t.stalled=false;count++;draw+=t.rank.stats?.beltPower??basePower;}
        foreach (var t in tiles)
        {
            t.stalled=t.quantity>0;
        if (t.quantity == 0)
            {
                if (!string.IsNullOrEmpty(t.source) && ports.HasOutput(t.source,t.filter)) Active(t);
                continue;
            }
            if (t.fromX != t.x || t.fromY != t.y) { Active(t); continue; }
            if (!string.IsNullOrEmpty(t.destination))
            {
                if (ports.Accept(t.destination,t.item,false)) Active(t);
            }
            else if (Next(t)?.quantity == 0) Active(t);
        }
        ActivePower=(float)draw;
        return count;
    }

    public void Advance(float seconds, float speed, float spacing)
    {
        if(seconds<=0 || speed<=0)return;
        phase=(phase+seconds*speed)%1;
        // A substep spans at most one tile even for the fastest custom tier.
        float fastest=speed;
        foreach(var tile in tiles)fastest=Math.Max(fastest,tile.rank.stats?.beltSpeed??speed);
        int steps=Math.Max(1,(int)Math.Ceiling(seconds*fastest));
        for(int i=0;i<steps;i++)Step(spacing,seconds/steps,speed);
    }

    void Step(float spacing,float dt,float speed)
    {
        foreach (var t in tiles)
        {
            t.occupied = t.quantity != 0;
            t.progress+=dt*(t.rank.stats?.beltSpeed??speed);
            t.tick=t.progress>=.999999f;
            if(!t.tick)continue;
            t.progress=Math.Max(0,t.progress-1);
            t.fromX = t.x;
            t.fromY = t.y;
            t.cooldown = Math.Max(0,t.cooldown - 1);
        }
        foreach (var t in tiles)
        {
            if (!t.occupied || !t.tick) continue;
            if (!string.IsNullOrEmpty(t.destination))
            {
                if (!ports.Accept(t.destination,t.item,true)) continue;
                Delivered++;
            }
            else
            {
                var next = Next(t);
                if (next == null || next.occupied || next.quantity != 0) continue;
                // Incoming cargo always traverses a full destination tile.
                // Carry the fractional frame after crossing the boundary in seconds.
                next.progress=Math.Min(.999999f,t.progress*(next.rank.stats?.beltSpeed??speed)/(t.rank.stats?.beltSpeed??speed));
                next.item = t.item;
                next.quantity = 1;
                next.fromX = t.x;
                next.fromY = t.y;
            }
            t.item = null;
            t.quantity = 0;
        }
        foreach (var t in tiles)
        {
            if (!t.tick || t.occupied || t.quantity != 0 || t.cooldown > 0 || string.IsNullOrEmpty(t.source)) continue;
            string id = ports.Take(t.source,t.filter);
            if (string.IsNullOrEmpty(id)) continue;
            t.item = id;
            t.quantity = 1;
            t.cooldown = spacing;
        }
    }

    public State Capture()
    {
        var state = new State { localClocks=true, phase = phase, delivered = Delivered };
        foreach (var t in tiles) state.tiles.Add(t.Copy());
        return state;
    }

    public static void Validate(State state, Func<int,int,bool> inside, Func<string,int,int,bool> linked,
        Func<string,bool> inbox)
    {
        if (state == null) return;
        if (state.delivered<0 || !(state.phase >= 0 && state.phase < 1) || state.tiles == null || state.inputs == null)
            throw new InvalidDataException("Invalid conveyor state");
        var seen = new HashSet<(int,int)>();
        foreach (var t in state.tiles)
        {
            if (t == null || !(t.progress>=0 && t.progress<1) || !inside(t.x,t.y) || !seen.Add((t.x,t.y)) ||
                (!string.IsNullOrEmpty(t.filter) && ((t.source!="storage" && !(t.source?.StartsWith("chest:",StringComparison.Ordinal) ?? false)) || ItemDatabase.Find(t.filter)==null)) ||
                t.direction < 0 || t.direction > 3 || Math.Abs((long)t.turn) > 1 || t.paid < 0 ||
                !(t.cooldown >= 0 && t.cooldown <= 100) || t.quantity < 0 || t.quantity > 1 ||
                (!string.IsNullOrEmpty(t.source) && !string.IsNullOrEmpty(t.destination)) ||
                (t.quantity == 0 ? !string.IsNullOrEmpty(t.item) : ItemDatabase.Find(t.item) == null ||
                    Math.Abs((long)t.x-t.fromX)+Math.Abs((long)t.y-t.fromY)>1) ||
                (!string.IsNullOrEmpty(t.source) && !linked(t.source,t.x,t.y)) ||
                (!string.IsNullOrEmpty(t.destination) && !linked(t.destination,t.x,t.y)))
                throw new InvalidDataException("Invalid conveyor tile or port");
        }
        var keys = new HashSet<(string,string)>();
        foreach (var input in state.inputs)
            if (input == null || !inbox(input.key) || ItemDatabase.Find(input.item)==null ||
                input.amount <= 0 || !keys.Add((input.key,input.item)))
                throw new InvalidDataException("Invalid machine inbox");
    }

    public void Restore(State state)
    {
        index.Clear();
        tiles.Clear();
        phase = state?.phase ?? 0;
        Delivered=state?.delivered ?? 0;
        if (state != null) foreach (var t in state.tiles)
        {
            t.rank??=new TierRules.State();
            var copy=t.Copy();
            if(!state.localClocks)copy.progress=phase;
            Add(copy);
        }
    }
}

// Staged ingredients are spent only on a manual production command.
public sealed class ConveyorInbox
{
    public readonly Dictionary<string,int> items = new Dictionary<string,int>();
    public int Total
    {
        get { int total=0; foreach (var n in items.Values) total+=n; return total; }
    }
    public int Count(string id) => items.TryGetValue(id,out var n) ? n : 0;
    public bool Accept(string id, CraftingRecipe recipe, bool commit, int capacity=0)
    {
        if (recipe?.ingredients == null || Count(id) >= (capacity>0?capacity:ItemDatabase.StackLimit(id))) return false;
        foreach (var ingredient in recipe.ingredients)
            if (ingredient != null && ingredient.itemId == id)
            {
                if (commit) items[id] = Count(id)+1;
                return true;
            }
        return false;
    }

    public bool Recover(Inventory inventory)
    {
        bool moved=false;
        foreach (var id in new List<string>(items.Keys))
        {
            int taken=inventory.TryAddItem(id,items[id]);
            if (taken==0) continue;
            items[id]-=taken;
            if (items[id]==0) items.Remove(id);
            moved=true;
        }
        return moved;
    }
    public bool Pay(Inventory inventory, Dictionary<string,int> costs)
    {
        var missing = new Dictionary<string,int>();
        foreach (var c in costs)
            if (c.Value > Count(c.Key)) missing.Add(c.Key,c.Value-Count(c.Key));
        if (missing.Count > 0 && (inventory==null || !inventory.TryExchange(missing,null,0))) return false;
        foreach (var c in costs)
        {
            int left = Count(c.Key) - c.Value;
            if (left > 0) items[c.Key] = left;
            else items.Remove(c.Key);
        }
        return true;
    }
}

