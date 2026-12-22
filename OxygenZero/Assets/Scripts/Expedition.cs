using System;
using System.IO;
using UnityEngine;

namespace OxygenZero
{
    public enum Condition { Broken, Ready, Carried, Installed }

    [Serializable]
    public sealed class Progress
    {
        public int version;
        public string ids;
        public Condition[] parts;
        public int found, records;
        public bool ending, buggy, cell, queen;
        public int[] stock, pack;
        public int upgrades;
        public bool Has(int index) => (upgrades & (1<<index))!=0;
        public bool CanPay(int a,int b,int c) => stock[0]>=a && stock[1]>=b && stock[2]>=c;
        public bool Purchase(int index)
        {
            if(index<0||index>=Workshop.Count||Has(index)||index>=3&&!buggy)return false;
            var price=Workshop.Price[index];
            if(!CanPay(price.x,price.y,price.z))return false;
            stock[0]-=price.x;stock[1]-=price.y;stock[2]-=price.z;
            upgrades|=1<<index;return true;
        }
        public bool RepairCar()
        {
            if(buggy||!cell||!CanPay(4,0,2))return false;
            stock[0]-=4;stock[2]-=2;buggy=true;return true;
        }
        public int Deposit(bool rescue)
        {
            int kept=0,remainder=0;
            for(int i=0;i<3;i++)
            {
                int n=pack[i];
                int safe=rescue?(n+remainder)/2:n;
                remainder=(remainder+n)%2;
                stock[i]+=safe;kept+=safe;pack[i]=0;
            }
            return kept;
        }


        public static Progress NewGame() => new Progress { version = 2, stock = new int[3], pack = new int[3], ids = "GDNAM", parts = new Condition[5] };
        public int Cargo => Array.IndexOf(parts, Condition.Carried);
        public int Installed
        {
            get { int total=0; foreach(var state in parts)if(state==Condition.Installed)total++;return total; }
        }
        public bool Valid()
        {
            if (stock==null || stock.Length!=3 || pack==null || pack.Length!=3 ||
                upgrades<0 || upgrades>=(1<<Workshop.Count) || !buggy && upgrades>=8 ||
                Array.Exists(stock,v=>v<0 || v>10000000) || Array.Exists(pack,v=>v<0 || v>10000000))return false;
            if (version != 2 || ids != "GDNAM" || parts == null || parts.Length != 5 ||
                found < 0 || found > 255 || records < 0 || records > 7) return false;
            int n = 0;
            for (int i = 0; i < 5; i++)
            {
                if ((int)parts[i] < 0 || (int)parts[i] > 3 || (parts[i] != Condition.Broken && !Known(i))) return false;
                if (parts[i] == Condition.Carried) n++;
            }
            return n <= 1 && (!ending || Installed == 5);
        }
        public bool Known(int i) => (found & (1 << i)) != 0;
        public bool Discover(int i)
        {
            if (i < 0 || i > 7 || Known(i)) return false;
            found |= 1 << i;
            return true;
        }
        public bool Repair(int id)
        {
            if (id==4 && !queen || parts[id] != Condition.Broken) return false;
            Discover(id);
            parts[id] = Condition.Ready;
            return true;
        }
        public bool Load(int id)
        {
            if (Cargo >= 0 || parts[id] != Condition.Ready) return false;
            parts[id] = Condition.Carried;
            return true;
        }
        public bool Install()
        {
            int id = Cargo;
            if (id < 0) return false;
            parts[id] = Condition.Installed;
            return true;
        }
        public void ReturnToBase()
        {
            int id = Cargo;
            if (id >= 0) parts[id] = Condition.Ready;
        }
    }

    public sealed class SaveService
    {
        readonly string file;
        public bool FromBackup { get; private set; }
        public SaveService(string folder) { file = Path.Combine(folder, "oxygen-v2.json"); }
        static Progress Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var p = JsonUtility.FromJson<Progress>(File.ReadAllText(path));
                return p != null && p.Valid() ? p : null;
            }
            catch (Exception e) { Debug.LogWarning("Partida ilegible. " + e.Message); return null; }
        }
        public Progress Resume()
        {
            Progress p = Read(file);
            FromBackup = p == null && (p = Read(file + ".bak")) != null;
            p?.ReturnToBase(); p?.Deposit(false);
            return p;
        }
        public bool Write(Progress p, bool reset = false)
        {
            if (!p.Valid()) return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                string tmp = file + ".tmp", bak = file + ".bak";
                File.WriteAllText(tmp, JsonUtility.ToJson(p, true));
                if (File.Exists(file))
                {
                    bool keep = !reset && Read(file) != null;
                    File.Replace(tmp, file, keep ? bak : null);
                }
                else File.Move(tmp, file);
                if (reset || !File.Exists(bak)) File.Copy(file, bak, true);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Error al guardar. " + e.Message); return false; }
        }
    }

    public enum AirEvent { None, Warning, Critical, Rescue, Refilled, Cancelled }
    public sealed class OxygenTank
    {
        public const int Full = 300;
        public int Capacity {get; private set;}=Full;
        public void SetCapacity(bool extended) { Capacity=extended?360:Full; Fill(); }
        public double Air { get; private set; } = Full;
        public float Charge { get; private set; }
        public int Hose { get; private set; } = -1;
        public bool Charging => Hose >= 0;
        public string Clock
        {
            get { int s = (int)Math.Ceiling(Air - 1e-6); return $"{s / 60:00}:{s % 60:00}"; }
        }
        public void Connect(int hose)
        {
            if (Air < Capacity && !Charging) { Hose = hose; Charge = 0; }
        }
        public void Disconnect() { Hose = -1; Charge = 0; }
        public void Fill() { Air = Capacity; Disconnect(); }
        public AirEvent Step(double dt, bool safe, bool nearHose)
        {
            bool cancelled = Charging && !nearHose;
            if (cancelled) Disconnect();
            if (Charging && safe)
            {
                Charge += (float)dt;
                if (Charge >= 3.99999f) { Fill(); return AirEvent.Refilled; }
            }
            if (!safe)
            {
                double old = Air;
                Air = Math.Max(0, Air - dt);
                if (Air < 0.0001 && old > 0) { Air = 0; return AirEvent.Rescue; }
                if (old > 30 && Air <= 30) return AirEvent.Critical;
                if (old > 90 && Air <= 90) return AirEvent.Warning;
            }
            return cancelled ? AirEvent.Cancelled : AirEvent.None;
        }
    }
}
