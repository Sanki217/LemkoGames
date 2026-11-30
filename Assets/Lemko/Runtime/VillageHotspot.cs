using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
namespace Lemko
{
    public sealed class VillageHotspot : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public GameSession session;
        public string activityId;
        public TMP_Text label;
        public SpriteRenderer highlight;
        bool hover,recommended;
        SpriteRenderer nameTag;
        Vector3 tagRest, labelRest;
        Color tagColor;
        float hoverAmount;
        bool CanEnter=>session && session.villagePanel && session.villagePanel.activeInHierarchy
            && (!session.journal || !session.journal.IsOpen) && (!session.menu || !session.menu.IsOpen);
        public void BindNameTag(SpriteRenderer sign) {
            nameTag=sign; tagRest=sign.transform.localPosition; labelRest=label.transform.localPosition;
            tagColor=sign.color;
        }
        public bool Recommended=>recommended;
        public void Recommend(bool value) { recommended=value; Draw(); }
        public void Refresh(bool completed) {
            recommended=false;
            string name=activityId=="FamilyTree" ? "Family Tree" : activityId;
            label.text=name;   // One short name tag; earned stars show completion.
            Draw();
        }
        void Draw() { if(highlight) highlight.enabled=false; }
        void Update() {
            if(!nameTag || !label) return;
            float target=hover && CanEnter ? 1 : 0;
            hoverAmount=GameSession.ReducedMotion ? target : Mathf.MoveTowards(hoverAmount,target,Time.unscaledDeltaTime*8);
            ApplyHover();
        }
        void ApplyHover() {
            if(!nameTag || !label) return;
            var lift=Vector3.up*(GameSession.ReducedMotion ? 0 : .06f*hoverAmount);
            nameTag.transform.localPosition=tagRest+lift;
            label.transform.localPosition=labelRest+lift;
            nameTag.color=Color.Lerp(tagColor,Look.Honey,hoverAmount);
        }
        public void OnPointerEnter(PointerEventData e) { hover=true; Draw(); if(CanEnter) Juice.Sound("hover"); }
        public void OnPointerExit(PointerEventData e) { hover=false; Draw(); }
        public void OnPointerClick(PointerEventData e) {
            if(e.button==PointerEventData.InputButton.Left && CanEnter) { Juice.Sound("click"); session.OpenActivity(activityId); }
        }
        void OnDisable() { hover=false; hoverAmount=0; ApplyHover(); Draw(); }
    }
}
