using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace Lemko
{
    public sealed class WeatherController : LearningActivity
    {
        public Slider temperature;
        public TMP_Text temperatureLabel;
        // Retained for existing scene and setup references.
        [HideInInspector] public Sprite outingIllustration;
        [HideInInspector] public Vector2 previewPosition=new Vector2(-5.5f,-1.35f);
        VocabularyEntry selected;
        bool temperatureAnimating;
        RectTransform mercury;
        bool thermometerBuilt;
        readonly List<(VocabularyEntry word,TMP_Text label,int low,int high)> temperatureLegend=new List<(VocabularyEntry,TMP_Text,int,int)>();
        readonly List<VocabularyEntry> options=new List<VocabularyEntry>();
        public VocabularyEntry Selected=>selected;
        public int ObservedTemperature {get;private set;}
        public bool TemperatureStage {get;private set;}
        protected override VocabularyEntry AnswerWord=>TemperatureStage ? Current.context : Current.word;

        protected override void BuildTask()
        {
            selected=null; TemperatureStage=false;
            prompt.text="What is it like outside?";
            prompt.GetComponent<HintPointer>().Bind(null,Session.tooltip);
            speak.interactable=false;
            // Use plausible temperatures from the condition's configured range.
            int first=Mathf.CeilToInt(Current.minTemperature/5f);
            int last=Mathf.FloorToInt(Current.maxTemperature/5f);
            ObservedTemperature=first<=last ? Random.Range(first,last+1)*5 : Current.minTemperature;
            WeatherAmbience.Show(taskRoot,Current.word);
            var weatherCard=new GameObject("Weather observation card",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            weatherCard.transform.SetParent(taskRoot,false);
            weatherCard.transform.localPosition=new Vector3(-5.4f,.2f,0);
            Pixels.Card(weatherCard,new Vector2(2.6f,2.4f),Look.Panel);
            weatherCard.color=Look.Paper; weatherCard.sortingOrder=1;
            var observation=new GameObject("Observed weather",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            observation.transform.SetParent(taskRoot,false);
            observation.transform.localPosition=new Vector3(-5.4f,.2f,0);
            observation.sprite=Current.word.sprite;
            observation.sortingOrder=2;
            Pixels.Native(observation.transform);

            temperature.onValueChanged.RemoveListener(TemperatureChanged);
            temperature.minValue=-30; temperature.maxValue=50;
            temperature.wholeNumbers=true; temperature.interactable=false;
            temperature.transition=Selectable.Transition.None;
            BuildThermometer();
            foreach(var entry in temperatureLegend)
                entry.label.text=entry.word.Translation(Session.Progress.english)+"\n"+entry.low+"–"+entry.high+" °C";
            temperature.gameObject.SetActive(false);
            temperatureLabel.gameObject.SetActive(false);
            ShowOptions();
        }
        // Reuse the game's outlined cards and vocabulary art for a read-only thermometer.
        // Legend ranges come from the same tasks that choose and judge the temperature.
        void BuildThermometer()
        {
            if(thermometerBuilt) return;
            thermometerBuilt=true;
            var root=(RectTransform)temperature.transform;
            if(temperature.handleRect) temperature.handleRect.gameObject.SetActive(false);
            temperature.handleRect=null; temperature.fillRect=null;
            temperature.SetDirection(Slider.Direction.BottomToTop,false);
            if(temperature.TryGetComponent<Image>(out var oldRail)) oldRail.enabled=false;
            root.anchorMin=root.anchorMax=root.pivot=new Vector2(.5f,.5f);
            root.anchoredPosition=new Vector2(-140,-35); root.sizeDelta=new Vector2(320,420);
            ThermometerImage(root,Look.Panel,Look.Paper,Vector2.zero,new Vector2(320,420),true);
            ThermometerImage(root,Look.Pill,Look.Ink,new Vector2(-125,0),new Vector2(32,340),true);
            ThermometerImage(root,Look.Pill,Look.Peach,new Vector2(-125,0),new Vector2(24,332),true);
            mercury=ThermometerImage(root,Look.Square,Look.Brick,new Vector2(-125,-160),new Vector2(14,1)).rectTransform;
            mercury.pivot=new Vector2(.5f,0);
            ThermometerImage(root,Look.Disc(24),Look.Brick,new Vector2(-125,-174),new Vector2(46,46));
            ThermometerImage(root,Look.Glow,Look.Alpha(Color.white,.55f),new Vector2(-133,-167),new Vector2(12,12));
            for(int value=-30;value<=50;value+=5) {
                float y=TemperatureY(value);
                bool major=value%10==0;
                ThermometerImage(root,Look.Square,Look.Ink,new Vector2(-99,y),new Vector2(major ? 14 : 8,2));
                if(major) ThermometerText(root,value.ToString(),new Vector2(-72,y),new Vector2(35,22),15);
            }
            foreach(var group in definition.tasks.Where(t=>t.context).GroupBy(t=>t.context).OrderBy(g=>g.Min(t=>t.minTemperature))) {
                int low=group.Min(t=>t.minTemperature), high=group.Max(t=>t.maxTemperature);
                float y=(TemperatureY(low)+TemperatureY(high))*.5f;
                Color color=high<0 ? Look.Water : high<=10 ? Look.Sage : high<=25 ? Look.Honey : Look.Brick;
                ThermometerImage(root,Look.Square,color,new Vector2(-46,y),new Vector2(6,Mathf.Max(4,TemperatureY(high)-TemperatureY(low))));
                var icon=ThermometerImage(root,group.Key.sprite,Color.white,new Vector2(-14,y),new Vector2(44,44));
                icon.preserveAspect=true;
                var caption=ThermometerText(root,"",new Vector2(88,y),new Vector2(130,48),17);
                temperatureLegend.Add((group.Key,caption,low,high));
            }
            temperatureLabel.rectTransform.SetParent(root,false);
            temperatureLabel.rectTransform.anchorMin=temperatureLabel.rectTransform.anchorMax=new Vector2(.5f,.5f);
            temperatureLabel.rectTransform.anchoredPosition=new Vector2(20,-183);
            temperatureLabel.rectTransform.sizeDelta=new Vector2(180,36);
            temperatureLabel.alignment=TextAlignmentOptions.Center; temperatureLabel.color=Look.Ink;
            temperatureLabel.fontSize=26;
            TemperatureChanged(temperature.value);
        }
        static float TemperatureY(float value)=>Mathf.Lerp(-160,160,Mathf.InverseLerp(-30,50,value));
        static Image ThermometerImage(Transform parent,Sprite sprite,Color color,Vector2 at,Vector2 size,bool sliced=false)
        {
            // Picture is exempt from the generic UI restyling pass.
            var image=new GameObject("Picture",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false); image.rectTransform.anchoredPosition=at; image.rectTransform.sizeDelta=size;
            image.sprite=sprite; image.color=color; image.raycastTarget=false;
            if(sliced) image.type=Image.Type.Sliced;
            return image;
        }
        TMP_Text ThermometerText(Transform parent,string text,Vector2 at,Vector2 size,float fontSize)
        {
            var label=new GameObject("Temperature marking",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(parent,false); label.rectTransform.anchoredPosition=at; label.rectTransform.sizeDelta=size;
            label.font=prompt.font; label.fontSize=fontSize; label.color=Look.Ink; label.alignment=TextAlignmentOptions.Center;
            label.text=text; label.raycastTarget=false;
            return label;
        }
        static int WeatherGroup(VocabularyEntry word)
        {
            if(word.id=="weather_wind") return 2;
            if(word.id=="weather_sunny" || word.id=="weather_rainbow") return 1;
            return 0;
        }
        void ShowOptions()
        {
            foreach(var token in tokens) { token.gameObject.SetActive(false); Destroy(token.gameObject); }
            tokens.Clear(); selected=null;
            options.Clear();
            var candidates=TemperatureStage ? definition.tasks.Select(t=>t.context).Where(w=>w).Distinct().ToList() : definition.pool.Distinct().ToList();
            Shuffle(candidates);
            options.Add(AnswerWord);
            foreach(var word in candidates) {
                if(options.Contains(word)) continue;
                if(!TemperatureStage && options.Any(w=>WeatherGroup(w)==WeatherGroup(word))) continue;
                options.Add(word);
                if(options.Count==3) break;
            }
            Shuffle(options);
            for(int i=0;i<options.Count;i++) {
                var word=options[i];
                float x=options.Count>3 ? .9f+(i%2)*3.8f : 2.8f;
                float y=1.3f-(options.Count>3 ? i/2 : i)*1.15f;
                var token=Token(word,new Vector2(x,y),"weather",t=>Choose(word),word.lemko,false);
                var size=new Vector2(options.Count>3 ? 3.6f : 5f,.9f);
                Pixels.Card(token.backing,size);
                token.GetComponent<BoxCollider2D>().size=size;
                token.caption.rectTransform.sizeDelta=size-new Vector2(.25f,.12f);
                token.caption.enableAutoSizing=true;
                token.caption.fontSizeMin=2;
                token.caption.fontSizeMax=5;
            }
        }
        protected override bool HasAnswer=>selected && !temperatureAnimating;

        IEnumerator ShowTemperature()
        {
            temperatureAnimating=true;
            float start=temperature.value;
            if(!GameSession.ReducedMotion) {
                for(float elapsed=0;elapsed<.7f;elapsed+=Time.unscaledDeltaTime) {
                    float progress=Mathf.SmoothStep(0,1,elapsed/.7f);
                    temperature.SetValueWithoutNotify(Mathf.Lerp(start,ObservedTemperature,progress));
                    TemperatureChanged(temperature.value);
                    yield return null;
                }
            }
            temperature.SetValueWithoutNotify(ObservedTemperature);
            TemperatureChanged(ObservedTemperature);
            temperatureAnimating=false;
        }
        void TemperatureChanged(float value)
        {
            if(temperatureLabel) temperatureLabel.text=value.ToString("0")+" °C";
            if(mercury) mercury.sizeDelta=new Vector2(14,Mathf.Max(1,TemperatureY(value)+160));
        }
        public void Choose(VocabularyEntry word)
        {
            if(!Ready || temperatureAnimating || !options.Contains(word)) return;
            selected=word;
            foreach(var token in tokens) if(token.Key=="weather")
                token.backing.color=token.view.Entry==word ? Look.Honey : Look.Paper;
        }
        public override void Submit()
        {
            if(!Ready || temperatureAnimating) return;
            if(!selected) return;
            bool correct=selected==AnswerWord;
            if(!TemperatureStage && correct) {
                Session.RecordAnswer(Current.word,true);
                Session.PresentFeedback(true);
                Juice.Sound("correct");
                TemperatureStage=true;
                prompt.text="What is it like outside?";
                temperature.gameObject.SetActive(true);
                temperatureLabel.gameObject.SetActive(true);
                ShowOptions();
                StartCoroutine(ShowTemperature());
                return;
            }
            Answer(correct,(TemperatureStage ? "temperature:" : "weather:")+selected.id,"");
        }
        public override void Close()
        {
            if(temperature) temperature.onValueChanged.RemoveListener(TemperatureChanged);
            base.Close(); selected=null; TemperatureStage=false; temperatureAnimating=false; options.Clear();
        }
    }
}
