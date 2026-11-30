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
        bool hover,recommended,completed;
        SpriteRenderer nameTag;
        Vector3 tagRest, labelRest;
        Quaternion tagRotation, labelRotation;
        Color tagColor;
        float hoverAmount;
        bool CanEnter=>session && session.villagePanel && session.villagePanel.activeInHierarchy
            && (!session.journal || !session.journal.IsOpen) && (!session.menu || !session.menu.IsOpen);
        public void BindNameTag(SpriteRenderer sign) {
            nameTag=sign; tagRest=sign.transform.localPosition; labelRest=label.transform.localPosition;
            tagColor=sign.color;
            tagRotation=sign.transform.localRotation; labelRotation=label.transform.localRotation;
            ApplyHover();
        }
        public bool Recommended=>recommended;
        public void Recommend(bool value) { recommended=value; Draw(); }
        public void Refresh(bool completed) {
            this.completed=completed;
            recommended=false;
            string name=activityId=="FamilyTree" ? "Family Tree" : activityId;
            label.text=name;
            Draw();
        }
        void Draw() { if(highlight) highlight.enabled=false; ApplyHover(); }
        void Update() {
            if(!nameTag || !label) return;
            float target=hover && CanEnter ? 1 : 0;
            hoverAmount=GameSession.ReducedMotion ? target : Mathf.MoveTowards(hoverAmount,target,Time.unscaledDeltaTime*8);
            ApplyHover();
        }
        void ApplyHover() {
            if(!nameTag || !label) return;
            var lift=Vector3.up*(GameSession.ReducedMotion ? 0 : .06f*hoverAmount);
            float sway=completed && isActiveAndEnabled && CanEnter && !GameSession.ReducedMotion
                ? Mathf.Sin(Time.unscaledTime*2.6f+tagRest.x)*1.8f : 0;
            lift+=Vector3.right*(sway*.025f);
            nameTag.transform.localPosition=tagRest+lift;
            label.transform.localPosition=labelRest+lift;
            var tilt=Quaternion.Euler(0,0,sway);
            nameTag.transform.localRotation=tagRotation*tilt;
            label.transform.localRotation=labelRotation*tilt;
            nameTag.color=completed ? Color.Lerp(Look.Sage,Look.Mint,hoverAmount) : Color.Lerp(tagColor,Look.Honey,hoverAmount);
        }
        public void OnPointerEnter(PointerEventData e) { hover=true; Draw(); if(CanEnter) Juice.Sound("hover"); }
        public void OnPointerExit(PointerEventData e) { hover=false; Draw(); }
        public void OnPointerClick(PointerEventData e) {
            if(e.button==PointerEventData.InputButton.Left && CanEnter) { Juice.Sound("click"); session.OpenActivity(activityId); }
        }
        void OnDisable() { hover=false; hoverAmount=0; ApplyHover(); Draw(); }
    }
}
