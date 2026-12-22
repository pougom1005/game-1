using UnityEngine;
using UnityEngine.InputSystem;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [DefaultExecutionOrder(-200)]
    public sealed class TownController : MonoBehaviour
    {
        public GrowthData growth;
        public CharacterStats player;
        public TownFacility[] facilities;
        public Transform startPoint, returnPoint;
        public TownFacility Nearest { get; private set; }
        public TownFacility Opened { get; private set; }
        WeaponController weapon;
        TownView ui;
        float previousScale;
        bool account;
        internal void OpenAccount()
        {
            account=true;
            ui.Account(this);
        }

        void Awake()
        {
            Campaign.Arrive(growth);
            player.transform.position=(Campaign.Returning ? returnPoint : startPoint).position;
            player.GetComponent<Health>().ProtectedInTown=true;
            weapon=player.GetComponent<WeaponController>();
            weapon.InTown=true;
        }

        void Start()
        {
            ui=new TownView(transform);
            Campaign.Changed+=Refresh;
            Refresh();
        }

        void Refresh()
        {
            player.ApplyProgress();
            if (weapon.Equipped!=Campaign.Weapon) weapon.SetWeapon(Campaign.Weapon);
            ui.Wallet();
            if(account) ui.Account(this);
            else if (Opened) ui.Show(this,Opened);
        }

        void Update()
        {
            if (Campaign.Loading) return;
            var keys=Keyboard.current;
            if (Opened || account)
            {
                if (keys?.escapeKey.wasPressedThisFrame==true) Close();
                return;
            }
            if(keys?.pKey.wasPressedThisFrame==true)
            {
                previousScale=Time.timeScale;
                Time.timeScale=0;
                OpenAccount();
                return;
            }
            // 시설을 미리 연결하고 가장 가까운 상호작용 지점을 고른다.
            float best=float.PositiveInfinity;
            TownFacility nearest=null;
            foreach (var f in facilities)
            {
                if (!f || !f.isActiveAndEnabled) continue;
                float d=(f.Point-(Vector2)player.transform.position).sqrMagnitude;
                if (d<=f.radius*f.radius && d<best) { nearest=f; best=d; }
            }
            if (Nearest!=nearest)
            {
                Nearest=nearest;
                ui.Prompt(nearest);
            }
            if (nearest && keys?.eKey.wasPressedThisFrame==true)
            {
                Opened=nearest;
                previousScale=Time.timeScale;
                Time.timeScale=0;
                ui.Prompt(null);
                ui.Show(this,nearest);
            }
        }

        public void Close()
        {
            if ((!Opened && !account) || Campaign.Loading) return;
            account=false;
            Opened=null;
            Nearest=null;
            ui.Hide();
            Time.timeScale=previousScale;
        }

        void OnDestroy()
        {
            Campaign.Changed-=Refresh;
            if ((Opened || account) && !Campaign.Loading) Time.timeScale=previousScale;
        }

#if UNITY_EDITOR
        [ContextMenu("테스트 / 활성 패스 한 레벨 경험치")]
        void GrantPassXp()
        {
            if(!Application.isPlaying || !Campaign.InTown || !Campaign.ActivePass) return;
            var pass=Campaign.ActivePass;
            int level=Campaign.Record.Track(pass).level;
            if(level>=50) return;
            Campaign.EarnXP(pass.Required(level));
            Campaign.Flush();
            Refresh();
        }

        [ContextMenu("테스트 / 성장 재화 지급")]
        void GrantTestFunds()
        {
            if (!Application.isPlaying || !Campaign.InTown) return;
            string key=System.Guid.NewGuid().ToString();
            Campaign.Grant(CurrencyType.ManaStone,100000,key+"/mana");
            Campaign.Grant(CurrencyType.AwakeningStone,1000000,key+"/awake");
        }
#endif
    }
}
