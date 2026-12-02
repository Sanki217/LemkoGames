using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Lemko
{
    public sealed class FarmController : LearningActivity
    {
        [SerializeField] ActivityDefinition numberVocabulary;
        TMP_Text numberLabel, taskInstruction;
        Image numberCard;
        Vector2 promptOrigin;
        public bool IsRepairTask => false;
        public bool WrongCount => Current!=null && placed.Count!=Current.quantity;
        public bool WrongAnimal => Current!=null && placed.Any(t=>t.view.Entry!=Current.word);
        public void ShakeNumberRequest() { if(numberCard) Juice.Shake(numberCard.transform,9); }
        public bool QuantityTasks => true;
        public const int maximumQuantity=9;
        protected override List<LearningTask> AvailableTasks() => definition.tasks.Where(t=>!QuantityTasks || t.quantity<=maximumQuantity).GroupBy(t=>QuantityTasks ? t.id : t.word.id).Select(g=>g.First()).ToList();
        protected override string ValidateContent() { var error=base.ValidateContent(); if(error!=null) return error;
            if(!numberVocabulary || AvailableTasks().Any(t=>!numberVocabulary.tasks.Any(n=>n.quantity==(QuantityTasks ? t.quantity : 1) && n.word))) return "Missing Farm number words.";
            return AvailableTasks().Count==0 ? "No Farm tasks in the selected quantity range." : null; }
        // The fenced pasture drawn in the backdrop: animals put there wander inside it.
        static readonly Rect Pasture=new Rect(-1.8f,-2f,6.8f,2f);
        readonly List<ActivityToken> placed=new List<ActivityToken>();
        // Every task brings a fresh group to the shelter: the animal asked for and five others from the whole farm.
        const int ShelterSize=6;
        readonly List<VocabularyEntry> shelter=new List<VocabularyEntry>();
        public IReadOnlyList<ActivityToken> Placed => placed;
        protected override void BuildTask()
        {
            placed.Clear();
            ShowRequest();
            var zone=Zone(new Vector2(1.5f,-1.3f),new Vector2(8.4f,3.3f),t=>Add(t.view.Entry));
            zone.droppedAt=(t,point)=>Add(t.view.Entry,taskRoot.InverseTransformPoint(point)); zone.GetComponent<SpriteRenderer>().color=Color.clear;
            // The animals wait in the shelter on the left.
            var others=definition.pool.Where(w=>w && w!=Current.word).Distinct().ToList(); Shuffle(others);
            shelter.Clear(); shelter.Add(Current.word); shelter.AddRange(others.Take(ShelterSize-1)); Shuffle(shelter);
            // They stand in the stalls drawn in the backdrop, at full size and without a card behind them.
            for(int i=0;i<shelter.Count;i++) {
                var token=Token(shelter[i],new Vector2(-7f+(i%2)*1.675f,1.4f-(i/2)*1.65f),"tray",t=>Add(t.view.Entry),draggable:true);
                token.backing.enabled=false; token.view.SpeakerOnPicture();
            }
            feedback.text="";
        }
        public bool Add(VocabularyEntry word)=>Add(word,null);
        public bool Add(VocabularyEntry word,Vector2? at)
        {
            if(!Ready || !definition.pool.Contains(word) || placed.Count>=12) return false;
            if(!QuantityTasks) { foreach(var old in placed) { old.gameObject.SetActive(false); Destroy(old.gameObject); } placed.Clear(); }
            var spot=at ?? new Vector2(Random.Range(Pasture.xMin,Pasture.xMax),Random.Range(Pasture.yMin,Pasture.yMax));
            spot=new Vector2(Mathf.Clamp(spot.x,Pasture.xMin,Pasture.xMax),Mathf.Clamp(spot.y,Pasture.yMin,Pasture.yMax));
            var token=Token(word,spot,"placed",Remove); placed.Add(token);
            token.backing.enabled=false; if(token.view.worldSpeaker) token.view.worldSpeaker.SetActive(false); Juice.Drop(token.transform,1.1f); Juice.Dust(Juice.WorldToScreen(token.transform.position+Vector3.down*.4f)); Juice.Sound("drop",1+placed.Count*.05f);
            var wander=token.gameObject.AddComponent<AnimalWander>(); wander.session=Session; wander.area=Pasture; wander.picture=token.view.worldPicture; return true;
        }
        public void Remove(ActivityToken token) { if(!Ready || !placed.Remove(token)) return; token.gameObject.SetActive(false); Destroy(token.gameObject); }
        protected override bool HasAnswer => placed.Count>0;
        void ShowRequest()
        {
            if(!numberLabel) {
                promptOrigin=prompt.rectTransform.anchoredPosition;
                var instruction=new GameObject("Farm task instruction",typeof(RectTransform),typeof(TextMeshProUGUI));
                instruction.transform.SetParent(prompt.transform.parent,false);
                taskInstruction=instruction.GetComponent<TMP_Text>(); taskInstruction.font=prompt.font;
                taskInstruction.fontSize=26; taskInstruction.color=Look.Ink; taskInstruction.alignment=TextAlignmentOptions.Center;
                taskInstruction.raycastTarget=false;
                taskInstruction.rectTransform.anchorMin=prompt.rectTransform.anchorMin;
                taskInstruction.rectTransform.anchorMax=prompt.rectTransform.anchorMax;
                taskInstruction.rectTransform.pivot=prompt.rectTransform.pivot;
                taskInstruction.rectTransform.sizeDelta=new Vector2(700,40);
                taskInstruction.rectTransform.anchoredPosition=promptOrigin+new Vector2(0,55);
                var card=new GameObject("Number word card",typeof(RectTransform),typeof(Image));
                card.transform.SetParent(prompt.transform.parent,false);
                card.transform.SetSiblingIndex(prompt.transform.GetSiblingIndex());
                numberCard=card.GetComponent<Image>(); numberCard.sprite=Look.Button;
                numberCard.type=Image.Type.Sliced; numberCard.color=Look.Paper; numberCard.raycastTarget=false;
                var label=new GameObject("Number word",typeof(RectTransform),typeof(TextMeshProUGUI),typeof(HintPointer));
                label.transform.SetParent(card.transform,false); numberLabel=label.GetComponent<TMP_Text>();
                numberLabel.rectTransform.anchorMin=Vector2.zero; numberLabel.rectTransform.anchorMax=Vector2.one;
                numberLabel.rectTransform.offsetMin=new Vector2(20,0); numberLabel.rectTransform.offsetMax=new Vector2(-20,0);
                numberLabel.font=prompt.font; numberLabel.alignment=TextAlignmentOptions.Center; numberLabel.color=Look.Ink;
                numberCard.rectTransform.anchorMin=prompt.rectTransform.anchorMin;
                numberCard.rectTransform.anchorMax=prompt.rectTransform.anchorMax;
                numberCard.rectTransform.pivot=prompt.rectTransform.pivot;
            }
            numberCard.gameObject.SetActive(true);
            taskInstruction.gameObject.SetActive(true); taskInstruction.text="Fill the pen with:";
            var number=numberVocabulary.tasks.First(t=>t.quantity==(QuantityTasks ? Current.quantity : 1)).word;
            numberLabel.text=Look.Word(number.lemko); prompt.text=Look.Word(Current.word.lemko);
            numberLabel.GetComponent<HintPointer>().Bind(number,Session.tooltip);
            foreach(var label in new[]{numberLabel,prompt}) { label.enableAutoSizing=true; label.fontSizeMin=20; label.fontSizeMax=32; label.fontSize=32; label.textWrappingMode=TextWrappingModes.NoWrap; }
            float a=Pixels.EvenUi(Mathf.Clamp(numberLabel.GetPreferredValues(numberLabel.text).x+64,220,340));
            float b=Pixels.EvenUi(Mathf.Clamp(prompt.GetPreferredValues(prompt.text).x+64,220,340));
            float left=promptOrigin.x-(a+16+b)*.5f;
            numberCard.rectTransform.sizeDelta=new Vector2(a,Pixels.EvenUi(Mathf.Clamp(prompt.preferredHeight+20,54,130)));
            numberCard.rectTransform.anchoredPosition=new Vector2(left+a*.5f,promptOrigin.y);
            prompt.rectTransform.sizeDelta=new Vector2(b-40,52);
            prompt.rectTransform.anchoredPosition=new Vector2(left+a+16+b*.5f,promptOrigin.y);
        }
        public override void Submit() {
            if(!Ready) return;
            bool correct=!WrongCount && !WrongAnimal;
            string explanation=correct ? "" : QuantityTasks ? (placed.Any(t=>t.view.Entry!=Current.word) ? "One animal is a different kind." : "You have "+placed.Count+", not "+Current.quantity+".") : "That is a different animal.";
            Answer(correct,string.Join("|",placed.Select(t=>t.view.Entry.id).OrderBy(s=>s)),explanation);
        }
        public override void Close() {
            if(numberCard) numberCard.gameObject.SetActive(false);
            if(taskInstruction) taskInstruction.gameObject.SetActive(false);
            placed.Clear();
            base.Close();
        }
    }
}
