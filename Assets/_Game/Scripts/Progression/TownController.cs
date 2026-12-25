using UnityEngine;
using UnityEngine.InputSystem;
using DarkFantasy.Data;

namespace DarkFantasy
{
    [DefaultExecutionOrder(-200)]
    public sealed partial class TownController : MonoBehaviour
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
        bool pets;
        PetController companion;
        float nextResetCheck;
        internal void OpenAccount()
        {
            ui.Prompt(null);
            account=true;
            ui.Account(this);
        }

        void Awake()
        {
            Campaign.Arrive(growth);
            ExpandDistrict();
            player.transform.position=(Campaign.Returning ? returnPoint : startPoint).position;
            PreparePlaza();
            player.GetComponent<Health>().ProtectedInTown=true;
            weapon=player.GetComponent<WeaponController>();
            weapon.InTown=true;
            companion=player.GetComponent<SkillController>().Pet;

            if(player.TryGetComponent(out InventoryDebugPanel bag)) bag.enabled=true;
        }

        void Start()
        {
            // 씬에는 꺼진 채 저장되어 있다. 자동 시전과 피해 판정은 InTown으로 막으므로 동작과 이펙트만 켠다.
            // 체력 컴포넌트의 초기화가 끝난 뒤여야 하므로 Awake가 아닌 여기서 켠다.
            if(player.TryGetComponent(out SkillController caster)) caster.enabled=true;
            if(player.TryGetComponent(out AttackPreview trail)) trail.enabled=true;
            ui=new TownView(transform);
            ui.Hud(this);
            Campaign.Changed+=Refresh;
            Refresh();
        }

        void Refresh()
        {
            player.ApplyProgress();
            if (weapon.Equipped!=Campaign.Weapon) weapon.SetWeapon(Campaign.Weapon);
            companion.SetPet(Campaign.Pet);
            ui.Wallet();
            if(pets) ui.Pets(this);
            else if(account) ui.Account(this);
            else if (Opened) ui.Show(this,Opened);
        }

        void Update()
        {
            if (Campaign.Loading) return;
            if(Time.unscaledTime>=nextResetCheck)
            {
                nextResetCheck=Time.unscaledTime+1;
                Campaign.RefreshGuild();
            }
            if(player.TryGetComponent(out InventoryDebugPanel bag) && !bag.Hidden) return;
            var keys=Keyboard.current;
            if (Opened || account)
            {
                if (keys?.escapeKey.wasPressedThisFrame==true) Close();
                return;
            }
            if(keys?.pKey.wasPressedThisFrame==true)
            {
                Menu(false);
                return;
            }
            // 시설을 미리 연결하고 가장 가까운 상호작용 지점을 고른다.
            float best=float.PositiveInfinity;
            TownFacility nearest=null;
            foreach (var f in facilities)
            {
                if (!f || !f.isActiveAndEnabled || !f.onMap) continue;
                float d=(f.Point-(Vector2)player.transform.position).sqrMagnitude;
                if (d<=f.radius*f.radius && d<best) { nearest=f; best=d; }
            }
            if (Nearest!=nearest)
            {
                Nearest=nearest;
                ui.Prompt(nearest);
            }
            if (nearest && keys?.fKey.wasPressedThisFrame==true) Visit(nearest);
        }

        internal void Shortcut(FacilityKind kind)
        {
            if(kind==FacilityKind.Shop || kind==FacilityKind.Growth || kind==FacilityKind.Guild)
                Visit(System.Array.Find(facilities,f=>f.kind==kind));
        }

        internal void Menu(bool settings)
        {
            if(Time.timeScale==0 || Campaign.Loading || Opened || account) return;
            previousScale=Time.timeScale;
            Time.timeScale=0;
            ui.Prompt(null);
            account=true;
            if(settings) ui.Settings(this);
            else ui.OpenPass(this);
        }

        // 마을 화면의 버튼이나 미궁 입구에서 연다. 입구에서 열면 돌아갈 수 있다.
        internal void OpenPets()
        {
            if(pets || account || Campaign.Loading) return;
            if(!Opened)
            {
                if(Time.timeScale==0) return;
                previousScale=Time.timeScale;
                Time.timeScale=0;
                ui.Prompt(null);
                account=true;
            }
            pets=true;
            ui.Pets(this);
        }

        internal void ClosePets()
        {
            if(!pets || !Opened) return;
            pets=false;
            ui.Show(this,Opened);
        }

        void Visit(TownFacility facility)
        {
            if (Time.timeScale==0 || Campaign.Loading || Opened || account || !facility || !facility.isActiveAndEnabled) return;
            previousScale=Time.timeScale;
            Time.timeScale=0;
            ui.Prompt(null);
            ShowFacility(facility);
        }

        internal void ShowFacility(TownFacility facility)
        {
            if (ui.OpenSection(this,facility.kind)) account=true;
            else
            {
                Opened=facility;
                ui.Show(this,facility);
            }
        }

        public void Close()
        {
            if ((!Opened && !account) || Campaign.Loading) return;
            account=false;
            pets=false;
            Opened=null;
            Nearest=null;
            ui.Hide();
            weapon.SuppressUiClick();
            Time.timeScale=previousScale;
        }

        void OnDestroy()
        {
            foreach(var asset in paving) if(asset) Destroy(asset);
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
