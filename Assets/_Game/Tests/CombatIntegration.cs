#if UNITY_EDITOR
using Labyrinth.Combat;
using UnityEngine;

public partial class TideGarden
{
    // Use a private, inactive fixture so checks never touch the active scene's run.
    public static void CheckCombatIntegration(CombatTuning data,System.Action<bool,string> check)
    {
        var random=Random.state;
        var fixture=new GameObject("Combat fixture"){hideFlags=HideFlags.HideAndDontSave};
        fixture.SetActive(false);
        try
        {
            var game=fixture.AddComponent<TideGarden>();
            game.LoadRoster();
            game.tuning=data;
            game.actions=new PlayerActions(data);
            game.StartPractice();
            void Step(bool attack=false,bool dash=false) =>
                game.SimulateFrame(.01f,Vector2.zero,Vector2.right,attack,dash,null);

            var goblin=game.enemies[0];
            int hp=goblin.hp;
            Step(attack:true);
            for(int i=0;i<9;i++) Step();
            check(goblin.hp==hp-data.first.damage,"first strike");
            check(goblin.impulse.x>0 && game.sparkCount>0,"knockback and sparks");
            for(int i=0;i<9;i++) Step();
            check(goblin.hp==hp-data.first.damage,"no repeated damage");

            game.StartPractice();
            check(game.Selected.weapon==Weapon.Sword && game.AttackRate==1,"warrior default");
            game.ActivateSignature(Vector2.right);
            check(game.AttackRate==1.5f && game.signature.Active,"warrior haste");
            Step(attack:true);
            check(Mathf.Abs(game.actions.Elapsed-.015f)<.0001f && game.shots.Count==0,"accelerated sword clock");
            game.signature.Advance(1);
            game.ActivateSignature(Vector2.right);
            check(game.signature.Remaining<4,"no stacking");
            game.signature.Advance(4);
            check(!game.signature.Active && game.AttackRate==1 && game.signature.Cooldown>0,"haste expires");
            game.signature.Advance(7);
            check(game.signature.Cooldown==0,"cooldown expires");

            game.hero=1;
            game.StartPractice();
            game.ActivateSignature(Vector2.right);
            check(game.Selected.weapon==Weapon.Dagger && game.signature.Active,"scout");
            game.hero=2;
            game.StartPractice();
            game.ActivateSignature(Vector2.right);
            check(game.shots.Count==7,"volley");
            game.StartPractice();
            goblin=game.enemies[0];
            hp=goblin.hp;
            Step(attack:true);
            check(game.shots.Count==1,"single arrow");
            for(int i=0;i<14;i++) Step();
            check(goblin.hp==hp-2 && game.shots.Count==0,"arrow impact");

            game.hero=0;
            game.StartPractice();
            game.actions.Reset();
            hp=game.hp;
            Step(attack:true);
            Step(dash:true);
            game.Hurt(Vector2.left);
            check(game.hp==hp && game.trailCount>0,"dash avoids damage");
            for(int i=0;i<17;i++) Step();
            check(game.enemies[0].hp==18 && game.hp==hp,"cancelled attack");
            check(Crosses(Vector2.zero,new Vector2(100,0),new Vector2(50,0),5),"fast projectile");

            game.StartPractice();
            for(int i=0;i<120;i++) Step();
            check(game.hp<game.MaxHp,"contact damage");
            check(Vector2.Distance(game.player,game.enemies[0].pos)>25,"contact separation");
        }
        finally
        {
            DestroyImmediate(fixture);
            Random.state=random;
        }
    }
}
#endif
