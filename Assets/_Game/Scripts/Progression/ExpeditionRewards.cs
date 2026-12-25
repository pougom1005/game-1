using System;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public sealed class ExpeditionRewards
    {
        readonly bool[] paidFloors=new bool[5];
        public readonly int[] kills=new int[5];
        public int Floors {get;private set;}
        public long TotalKills {get;private set;}
        public double FloorReward {get;private set;}
        public double KillReward {get;private set;}
        public double Seconds {get;internal set;}
        public bool Retired {get;internal set;}
        public bool NewRecord {get;internal set;}
        public double Rate {get;private set;}=1;

        // 처치별 반올림을 하지 않고 최종 합계에서만 기존 정산 방식으로 정수화한다.
        public int Amount=>(int)Math.Min(int.MaxValue,Math.Round((FloorReward+KillReward)*Rate));
        public void AddKill(LabyrinthRunState run,Goal grade)
        {
            int i=(int)grade;
            if(run.Ended || i<0 || i>=kills.Length) return;
            var data=run.Balance;
            kills[i]++;
            TotalKills++;
            KillReward+=data.killPayout[i]*Math.Pow(data.payoutGrowth,run.Floor-1)*Factor(run);
        }
        public void ClearFloor(LabyrinthRunState run)
        {
            int index=run.Floor-1;
            if(run.Ended || run.StageNumber!=5 || paidFloors[index]) return;
            paidFloors[index]=true;
            Floors++;
            FloorReward+=run.Balance.floorPayout[index]*Factor(run);
        }
        internal void Write(ProgressRecord.SavedRun save)
        {
            paidFloors.CopyTo(save.paidFloors,0);
            kills.CopyTo(save.kills,0);
            save.floorReward=FloorReward;
            save.killReward=KillReward;
            save.seconds=Seconds;
        }
        internal void Read(ProgressRecord.SavedRun save)
        {
            save.paidFloors.CopyTo(paidFloors,0);
            save.kills.CopyTo(kills,0);
            FloorReward=save.floorReward;
            KillReward=save.killReward;
            Seconds=save.seconds;
            Floors=0;
            TotalKills=0;
            foreach(bool paid in paidFloors) if(paid) Floors++;
            foreach(int count in kills) TotalKills+=count;
        }
        double Factor(LabyrinthRunState run)
        {
            Rate=run.Balance.ranks[run.Tier].reward;
            return run.Data.kind==LabyrinthKind.AwakeningLabyrinth?run.Balance.awakeningPayout:1;
        }

        internal void Record(LabyrinthRunState run,ProgressRecord.Expedition history)
        {
            Rate=run.Balance.ranks[run.Tier].reward;
            history.attempts++;
            history.kills+=TotalKills;
            history.seconds+=Seconds;
            if(run.Floor>history.floor || run.Floor==history.floor && run.StageNumber>history.stage)
            {
                history.floor=run.Floor;
                history.stage=run.StageNumber;
                NewRecord=true;
            }
            if(Amount>history.highestReward) {history.highestReward=Amount;NewRecord=true;}
            if(!run.Cleared || !run.Final) return;
            if(history.clears++==0 || Seconds<history.fastest)
            {
                history.fastest=Seconds;
                NewRecord=true;
            }
        }
    }
}
