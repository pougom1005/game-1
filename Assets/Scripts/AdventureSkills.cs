using System.Collections.Generic;
using UnityEngine;

public sealed partial class Adventure
{
    int skillFilter, skillPage;
    bool showRelics;
    readonly List<int> shownSkills=new();

    void SkillList(bool shopping)
    {
        dirty |= run.UpgradeStock();
        int y=shopping?167:219;
        if (shopping)
        {
            Label(190,115,675,"스킬 구매   ·   효과의 피해 수치는 기본 공격에 더해집니다",Pale,18);
            if(Button(24,y,170,"상점으로")) { panel="상점"; return; }
        }
        else
        {
            if(Button(24,y,170,"기본 공격 복원",run.faces[face]!=0)) run.Fit(face,0);
            if(Button(205,y,124,"보유만")) { skillFilter=0;skillPage=0; }
        }
        if(Button(340,y,120,skillFilter==1?"◆ 검술":"검술")) { skillFilter=1;skillPage=0; }
        if(Button(471,y,120,skillFilter==2?"◆ 마법":"마법")) { skillFilter=2;skillPage=0; }
        Label(605,y+4,292,shopping?"가격은 골드 기준":skillFilter==0?"보유 스킬  ·  눌러서 장착":$"{face+1}번 면에 장착",Gold,17,true);
        shownSkills.Clear();
        for(int id=1;id<DieSkill.All.Length;id++)
        {
            var skill=DieSkill.All[id];
            if(skillFilter==0 ? run.stock[id]>0 : skill.magic==(skillFilter==2)) shownSkills.Add(id);
        }
        int perPage=shopping?6:5;
        int pages=Mathf.Max(1,(shownSkills.Count+perPage-1)/perPage);
        skillPage=Mathf.Clamp(skillPage,0,pages-1);
        if(shownSkills.Count==0) Label(22,341,875,"보관 중인 스킬이 없습니다. 장착한 면을 선택해 기본 공격으로 복원할 수 있어요.",Dim,18,true);
        for(int index=0;index<perPage;index++)
        {
            int item=skillPage*perPage+index;
            if(item>=shownSkills.Count) break;
            int id=shownSkills[item];
            var skill=DieSkill.All[id];
            int row=y+51+index*45;
            int price=skill.Price-(run.rescued>0?3:0);
            bool enabled=shopping ? run.gold>=price : run.stock[id]>0 && run.faces[face]!=id;
            string action=shopping?$"{price} 골드":run.faces[face]==id?"장착 중":run.stock[id]>0?"장착":"미보유";
            Fill(24,row,870,41,Slate);
            Color color=skill.grade switch {2=>new Color32(132,203,237,255),3=>new Color32(216,165,251,255),4=>Gold,_=>Pale};
            Fill(24,row,4,41,color);
            Label(34,row+2,96,$"{Expedition.Grades[skill.grade]} {(skill.magic?"마법":"검술")}",color,16);
            Label(130,row+2,114,skill.name,Pale,17);
            Label(244,row+2,380,skill.description,Pale,16);
            Label(625,row+2,155,$"용량 {skill.cost}   ×{run.stock[id]}",Dim,17,true);
            if(Button(782,row,112,action,enabled,41))
            {
                if(shopping)
                {
                    run.gold-=price;
                    run.stock[id]++;
                    run.note=$"{skill.name} 구매 · 보유 {run.stock[id]}개";
                }
                else run.Fit(face,id);
            }
        }
        if(Button(24,503,112,"이전",skillPage>0)) skillPage--;
        Label(140,506,95,$"{skillPage+1} / {pages}",Pale,18,true);
        if(Button(240,503,112,"다음",skillPage+1<pages)) skillPage++;
        if(!shopping && skillFilter==0) Label(358,506,267,"보유 스킬만 표시",Dim,16,true);
    }
}
