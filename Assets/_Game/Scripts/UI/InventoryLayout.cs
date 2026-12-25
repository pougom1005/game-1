using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using DarkFantasy.Data;

namespace DarkFantasy
{
    public sealed partial class InventoryBagView
    {
        [Range(.1f,.6f)] public float holdSeconds=.23f;
        static readonly Key[] keys={Key.Delete,Key.Backspace,Key.X,Key.G};
        public static Key DiscardKey=>keys[Mathf.Clamp(PlayerPrefs.GetInt("Bag.Discard",0),0,keys.Length-1)];
        public static void NextDiscardKey()
        {
            PlayerPrefs.SetInt("Bag.Discard",(System.Array.IndexOf(keys,DiscardKey)+1)%keys.Length);
            PlayerPrefs.Save();
        }
        RectTransform popup,modal;
        Image portrait,itemImage,progress;
        Text stats,values,title,body,question,level,help;
        // 확인 창은 하나만 쓴다. 확정할 동작이 있는 동안 다른 가방 입력을 막는다.
        System.Action accepted;
        LabyrinthManager dungeon;
        PlayerMovement mover;
        SpriteRenderer figure;
        public bool Confirming=>accepted!=null;
        // 창 너비와 오른쪽 시너지 영역의 왼쪽 끝. 상세 창도 이 영역 위에 연다.
        const float WindowWidth=1660, SideX=1206;
        static readonly Color panelInk=new Color32(27,26,34,255);
        static RectTransform Place(Component obj,Transform parent,float x,float y,float w,float h)
        {
            var rect=(RectTransform)obj.transform;
            rect.SetParent(parent,false);
            rect.localScale=Vector3.one;
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.up;
            rect.anchoredPosition=new Vector2(x,-y);
            rect.sizeDelta=new Vector2(w,h);
            return rect;
        }
        Image Plate(Transform parent,string name,float x,float y,float w,float h,Color tint)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            Place(image,parent,x,y,w,h);
            image.color=tint;
            return image;
        }
        Text Label(Transform parent,string value,float x,float y,float w,float h,int pt=23)
        {
            var t=new GameObject("Label",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            Place(t,parent,x,y,w,h);
            t.font=font;t.fontSize=pt;t.text=value;t.raycastTarget=false;
            t.alignment=TextAnchor.MiddleLeft;
            return t;
        }
        static void Stretch(Image image,float inset)
        {
            var r=image.rectTransform;
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
            r.offsetMin=Vector2.one*inset;r.offsetMax=-Vector2.one*inset;
        }
        void LayoutBag()
        {
            dungeon=FindAnyObjectByType<LabyrinthManager>();
            var scaler=GetComponentInParent<CanvasScaler>();
            if(scaler) scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            // 마을에서는 화폐와 바로가기 HUD(순서 5000) 위에 가방을 연다.
            if(Campaign.InTown && scaler && scaler.TryGetComponent(out Canvas canvas)) canvas.sortingOrder=5001;
            foreach(Transform child in window) child.gameObject.SetActive(false);
            window.anchorMin=window.anchorMax=window.pivot=Vector2.one*.5f;
            window.anchoredPosition=Vector2.zero;
            window.sizeDelta=new Vector2(WindowWidth,1010);
            Plate(window,"Iron",0,0,WindowWidth,1010,new Color32(15,14,20,255));
            // 왼쪽은 캐릭터 정보, 가운데는 슬롯과 휴지통, 오른쪽은 시너지다.
            Plate(window,"Hero",22,86,402,894,panelInk);
            Plate(window,"Slots",440,86,750,894,panelInk);
            Plate(window,"Synergies",SideX,86,432,894,panelInk);
            Label(window,"소지품",36,14,330,58,33);
            help=Label(window,"",452,16,1100,52,21);
            void Put(Component c,float x,float y,float w,float h)
            {
                Place(c,window,x,y,w,h);
                c.gameObject.SetActive(true);
                c.transform.SetAsLastSibling();
                if(c is Text t) { t.fontSize=22;t.color=Color.white;t.alignment=TextAnchor.MiddleLeft; }
            }
            Put(close,1580,18,48,48);
            portrait=Plate(window,"Portrait",143,124,160,160,Color.white);
            portrait.preserveAspect=true;
            level=Label(window,"",52,292,346,106,24);
            level.alignment=TextAnchor.MiddleCenter;
            progress=Plate(window,"Experience",56,408,330,7,cyan);
            Put(weapon,48,446,350,92);
            weapon.caption.rectTransform.anchorMin=weapon.caption.rectTransform.anchorMax=Vector2.up;
            Place(weapon.caption,weapon.transform,95,12,245,62);
            weapon.caption.alignment=TextAnchor.MiddleLeft;
            weapon.badge.gameObject.SetActive(false);
            // 예전 배치의 자물쇠 장식은 무기 칸 밖으로 벗어나 보관함 글자를 가리므로 끈다.
            foreach(var part in weapon.GetComponentsInChildren<Transform>(true)) if(part.name is "Lock" or "Arch") part.gameObject.SetActive(false);
            Stretch(weapon.surface,3);
            Place(weapon.icon,weapon.transform,12,10,72,72);
            weapon.icon.rectTransform.pivot=Vector2.one*.5f;
            weapon.icon.rectTransform.anchoredPosition=new Vector2(48,-46);
            weapon.icon.preserveAspect=true;
            stats=Label(window,"공격력\n방어력\n체력\n치명타 확률\n치명타 피해\n이동 속도",60,550,170,408,25);
            values=Label(window,"",200,550,195,408,25);
            values.alignment=TextAnchor.MiddleRight;
            stats.lineSpacing=values.lineSpacing=1.62f;
            Label(window,"장착",470,93,145,44,26);
            Put(occupancy,560,93,300,44);
            // 한 줄에 5칸씩, 장착 세 줄과 보관 두 줄. 아이템 카드를 비율 그대로 조금 줄여 놓는다.
            const int wide=5;
            const float pitch=133,size=.86f;
            float stored=140+pitch*Mathf.Ceil(SharedSlots.EquippedCapacity/(float)wide)+2;
            Plate(window,"Divider",468,stored,490,2,new Color32(134,111,102,255));
            Label(window,"보관",470,stored+4,90,44,25);
            Put(storedCount,560,stored+4,300,44);
            System.Array.Resize(ref slots,EquipmentRules.TotalSlots);
            for(int i=0;i<slots.Length;i++)
            {
                if(!slots[i]) slots[i]=Instantiate(slots[0],window,false);
                int cell=SharedSlots.IsEquipped(i)?i:i-SharedSlots.EquippedCapacity;
                Put(slots[i],470+100*(cell%wide),(cell==i?140:stored+50)+pitch*(cell/wide),104,144);
                slots[i].transform.localScale=Vector3.one*size;
            }
            Put(message,466,877,700,44);
            Put(confirm,477,922,332,48);Put(cancel,827,922,230,48);
            BuildTrash();
            Put(synergyTitle,SideX+26,101,375,54);
            for(int i=0;i<synergies.Length;i++)
            {
                Put(synergies[i],SideX+26,166+i*77,371,67);
                synergies[i].MakeClear();
            }
            Put(previous,SideX+26,632,76,46);Put(next,SideX+314,632,76,46);Put(pageLabel,SideX+164,632,130,46);
            Put(effect,SideX+30,690,370,270);
            effect.alignment=TextAnchor.UpperLeft;effect.supportRichText=true;
            popup=Plate(window,"Item popup",0,0,448,360,new Color32(48,45,56,255)).rectTransform;
            // 바깥 판은 속성·희귀도 색 테두리, 안쪽 판은 설명 배경이다.
            var fill=Plate(popup,"Fill",0,0,0,0,new Color32(38,35,45,255)).rectTransform;
            fill.anchorMin=Vector2.zero;fill.anchorMax=Vector2.one;
            fill.offsetMin=Vector2.one*3;fill.offsetMax=-Vector2.one*3;
            itemImage=Plate(popup,"Item",18,18,77,77,Color.white);itemImage.preserveAspect=true;
            title=Label(popup,"",110,10,284,95,23);
            // 바깥을 누르거나 Esc를 눌러도 닫히지만 마우스만으로도 바로 찾을 수 있게 버튼을 둔다.
            var shut=Plate(popup,"상세 닫기",402,10,36,36,new Color32(96,54,63,255));
            closePopup=shut.gameObject.AddComponent<Button>();
            closePopup.navigation=new Navigation{mode=Navigation.Mode.None};
            closePopup.onClick.AddListener(ClosePopup);
            Label(shut.transform,"×",0,0,36,36,24).alignment=TextAnchor.MiddleCenter;
            body=Label(popup,"",21,106,406,244,21);
            body.alignment=TextAnchor.UpperLeft;

            BuildTrade();
            BuildRewards();
            modal=Plate(window,"Discard",0,0,WindowWidth,1010,new Color(0,0,0,.75f)).rectTransform;
            Plate(modal,"Confirmation",480,355,700,300,panelInk);
            question=Label(modal,"",515,379,630,117,28);
            question.alignment=TextAnchor.MiddleCenter;
            question.resizeTextForBestFit=true;question.resizeTextMinSize=18;question.resizeTextMaxSize=28;
            effectPanel=Plate(modal,"Change",480,667,700,316,panelInk).gameObject;
            effectText=Label(effectPanel.transform,"",30,14,640,288,20);
            effectText.alignment=TextAnchor.UpperLeft;
            effectText.resizeTextForBestFit=true;effectText.resizeTextMinSize=13;effectText.resizeTextMaxSize=20;
            void Choice(string value,int x,UnityEngine.Events.UnityAction click)
            {
                var image=Plate(modal,value,x,532,261,74,new Color32(96,54,63,255));
                image.gameObject.AddComponent<Button>().onClick.AddListener(click);
                Label(image.transform,value,0,0,261,74,26).alignment=TextAnchor.MiddleCenter;
            }
            Choice("확인",543,()=>
            {
                var action=accepted;
                CloseModal();
                action?.Invoke();
            });
            Choice("취소",855,CloseModal);
            mover=inventory.GetComponent<PlayerMovement>();
            figure=inventory.transform.Find("Visual")?.GetComponent<SpriteRenderer>();
            Dismiss();
        }

        Button closePopup;
        Image trash;
        // 슬롯 오른쪽에 두는 휴지통. 끌어온 아이템을 놓으면 확인 창을 거쳐 삭제한다.
        void BuildTrash()
        {
            trash=Plate(window,"Trash",1044,678,90,90,trashIdle);
            trash.rectTransform.localScale=Vector3.one*.8f;
            Color32 metal=new(139,134,150,255),dark=new(70,66,80,255);
            void Bit(float x,float y,float w,float h,Color32 color)=>Plate(trash.transform,"Bin",x,y,w,h,color).raycastTarget=false;
            Bit(37,9,16,4,metal);Bit(33,12,4,5,metal);Bit(53,12,4,5,metal);
            Bit(23,17,44,6,metal);
            Bit(27,26,36,34,metal);Bit(30,60,30,3,metal);
            for(int i=0;i<3;i++) Bit(33+i*10,30,4,27,dark);
            Label(trash.transform,"휴지통",0,64,90,24,18).alignment=TextAnchor.MiddleCenter;
        }
        static readonly Color32 trashIdle=new(47,44,56,255),trashHot=new(150,42,48,255);
        bool OnTrash(UnityEngine.EventSystems.PointerEventData e)
        {
            var hit=e.pointerCurrentRaycast.gameObject;
            return hit && hit.transform.IsChildOf(trash.transform);
        }
        void MarkTrash(bool hot) { if(trash) trash.color=hot?trashHot:trashIdle; }

        // 확인 전까지 데이터는 원래 슬롯에 그대로 있다. 취소하면 아무것도 바뀌지 않는다.
        void AskTrash(SharedSlots.Entry entry)
        {
            if(Confirming || entry==null || inventory.Slots[entry.Slot]!=entry) return;
            Ask(entry.Item.displayName+"\n이 아이템을 삭제하시겠습니까?",()=>Remove(entry));
        }

        // 같은 스킬이 여러 개여도 선택한 인스턴스 하나만 제거한다. 태그, 시너지, 능력치는 슬롯 이벤트로 즉시 갱신된다.
        void Remove(SharedSlots.Entry entry)
        {
            if(inventory.Slots[entry.Slot]==entry) inventory.Unequip(entry.Slot);
        }

        // change를 넘기면 확인 창 아래에 바뀌는 내용(시너지 등)을 함께 보여 준다.
        void Ask(string text,System.Action action,string change="")
        {
            accepted=action;
            question.text=text;
            effectText.text=change;
            effectPanel.SetActive(change.Length>0);
            Hovering();
            modal.gameObject.SetActive(true);
            modal.SetAsLastSibling();
        }

        void CloseModal()
        {
            accepted=null;
            modal.gameObject.SetActive(false);
            Hovering();
        }

        internal void RequestConfirm()
        {
            if(!Confirming && owner.Comparing) owner.ConfirmReplacement();
        }

        void LateUpdate()
        {
            if(!owner || owner.Hidden) return;
            var hero=inventory.Stats;
            var v=hero.Final;
            // 걷다가 가방을 열어도 초상은 서 있는 모습으로 보여 준다.
            if(figure) { portrait.sprite=figure.GetComponentInParent<HeroMotion>() is { Idle: not null } motion?motion.Idle:figure.sprite;portrait.color=figure.color; }
            portrait.enabled=portrait.sprite;
            var run=dungeon?dungeon.Run?.Economy:null;
            string name=hero.Class?hero.Class.displayName:"";
            level.text=run==null?$"{name}\nLv. {Campaign.Record.level}":$"{name}   미궁 Lv. {run.Level}\n{run.Experience:N0} / {run.Required:N0} EXP";
            progress.gameObject.SetActive(run!=null);
            if(run!=null) progress.rectTransform.sizeDelta=new Vector2(330*Mathf.Clamp01((float)run.Experience/Mathf.Max(1,run.Required)),7);
            // 든 무기로 때릴 때 전투 계산이 읽는 값을 그대로 표시한다. 시너지의 공격력과 치명타 확률은 들어가고,
            // 근접 피해나 주는 피해처럼 피해에 따로 곱하는 증가는 공격력에 합치지 않는다.
            var hit=new DamageInfo(inventory.gameObject,null,gear.Equipped,v);
            values.text=$"{DamageCalculator.Attack(hit):0.##}\n{hero.Health.EffectiveDefense:0.##}\n{hero.CurrentHealth:0.#} / {hero.Health.Maximum:0.#}\n"+
                $"{DamageCalculator.CriticalChance(hit)*100:0.#}%\n{v.criticalMultiplier*100:0.#}%\n{v.moveSpeed*(mover?Mathf.Max(0,mover.SpeedMultiplier):1):0.##}";
            help.text=owner.Rewards!=null?"클릭  상세 정보     끌기  기존 아이템과 교체·빈 칸에 넣기·휴지통에 포기     ·     Esc  돌아가기":owner.Comparing?"교체할 슬롯을 클릭     Enter  확정     Esc  취소 (새 아이템을 획득하지 않습니다)":$"클릭  상세 정보     길게 끌기  이동·교환·휴지통     {KeyName(DiscardKey)}  버리기     E  가방     Esc  닫기";
        }
        public static string KeyName(Key key)=>key==Key.Delete?"Delete":key.ToString();
        void ShowPopup(Card card,bool visible,BagCell source)
        {
            // 보상 처리 중에는 마우스를 올린 칸이나 누른 보상(source 없음)만 설명한다.
            if(owner.Rewards!=null && source && source!=hover) return;
            equipped.root.SetActive(false);incoming.root.SetActive(false);
            popup.gameObject.SetActive(visible);
            if(!visible) return;
            itemImage.sprite=card.icon.sprite;itemImage.enabled=itemImage.sprite;
            title.color=card.category.color;
            popup.GetComponent<Image>().color=card.category.color;
            title.text=card.title.text+"\n"+card.category.text;
            closePopup.gameObject.SetActive(owner.Rewards==null || !source);
            body.text=Body(card);
            float h=Mathf.Clamp(body.preferredHeight+139,239,850);
            body.rectTransform.sizeDelta=new Vector2(406,h-122);
            body.resizeTextForBestFit=true;body.resizeTextMinSize=14;body.resizeTextMaxSize=21;
            // 보상 처리 중 마우스를 올린 칸은 그 높이에, 누른 보상은 아래의 고정된 자리에 연다.
            if(owner.Rewards!=null && source)
            {
                var rect=(RectTransform)source.transform;
                // 보상 목록과 슬롯을 가리지 않도록 언제나 오른쪽 시너지 목록 위에 연다.
                float top=window.rect.yMax-window.InverseTransformPoint(rect.position).y;
                Place(popup,window,SideX-8,Mathf.Clamp(top,12,998-h),448,h);
                popup.SetAsLastSibling();
                return;
            }
            // 슬롯을 가리지 않는 오른쪽 한 자리에 연다. 다른 아이템을 누르면 같은 자리에서 내용만 바뀐다.
            Place(popup,window,SideX-8,86,448,h);
            popup.SetAsLastSibling();
        }
        void Dismiss()
        {
            popup.gameObject.SetActive(false);
            CloseModal();
        }
        bool BagInput(Keyboard k)
        {
            if(Confirming)
            {
                if(k.escapeKey.wasPressedThisFrame) CloseModal();
                return true;
            }
            if(owner.Rewards!=null)
            {
                if(InspectInput(k)) return true;
                if(k.escapeKey.wasPressedThisFrame && !Dragging) owner.Rewards.Back();
                else if(k.bKey.wasPressedThisFrame && count>synergies.Length) ChangePage(page+1<Pages ? 1 : -page);
                return true;
            }
            if(owner.Comparing) return false;
            if(k[DiscardKey].wasPressedThisFrame && owner.Selected!=null && !Dragging)
            {
                var entry=owner.Selected;
                Ask(entry.Item.displayName+"\n이 아이템을 버리시겠습니까?",()=>Discard(entry));
                return true;
            }
            if(!owner.HasDetails) return false;
            if(k.escapeKey.wasPressedThisFrame) { owner.CloseDetails();return true; }
            var m=Mouse.current;
            if(m!=null && m.leftButton.wasPressedThisFrame)
            {
                bool Hit(RectTransform r)=>RectTransformUtility.RectangleContainsScreenPoint(r,m.position.ReadValue());
                if(!Hit(popup) && !Hit((RectTransform)weapon.transform) &&
                   !System.Array.Exists(slots,s=>Hit((RectTransform)s.transform))) owner.CloseDetails();
            }
            return false;
        }
        void Discard(SharedSlots.Entry entry)
        {
            if(owner.Selected==entry) Remove(entry);
            owner.CloseDetails();
        }
        static string TargetName(SkillTarget t)=>t switch {
            SkillTarget.Nearest=>"가장 가까운 적",SkillTarget.Random=>"무작위 적",SkillTarget.Aim=>"조준 방향",
            SkillTarget.AroundOwner=>"자신 주변",SkillTarget.AroundTarget=>"대상 주변",_=>"자신"};
        static string TriggerName(RelicEffect fx)=>fx.trigger switch {
            RelicTrigger.Always=>"상시", RelicTrigger.HealthRatio=>$"체력 비율 {fx.threshold:P0}",
            RelicTrigger.HasStatus=>StatusName(fx.requiredStatus)+" 상태",RelicTrigger.PlayerState=>StateName(fx.requiredState),
            RelicTrigger.BasicHit=>"기본 공격 적중",RelicTrigger.SkillHit=>"스킬 적중",RelicTrigger.DirectHit=>"직접 적중",
            RelicTrigger.Critical=>"치명타",RelicTrigger.Damaged=>"피격",RelicTrigger.Kill=>"처치",
            RelicTrigger.DodgeStarted=>"회피 시작",RelicTrigger.DodgeCompleted=>"회피 완료",
            RelicTrigger.StatusApplied=>"상태 부여",_=>"스킬 시전"};
        static string StatusName(StatusEffectType type)=>type switch {
            StatusEffectType.Burn=>"화상",StatusEffectType.Pressure=>"수압",StatusEffectType.Freeze=>"빙결",
            StatusEffectType.Shock=>"감전",StatusEffectType.Spread=>"확산",StatusEffectType.Collapse=>"붕괴",
            StatusEffectType.Poison=>"중독",StatusEffectType.Blessing=>"축복",
            StatusEffectType.Slow=>"둔화",_=>"저주"};
        static string StateName(PlayerState state)=>state switch {
            PlayerState.Idle=>"정지 중",PlayerState.Moving=>"이동 중",PlayerState.Dodging=>"회피 중",_=>"빙결 중"};
    }
}
