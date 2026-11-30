using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace Lemko
{
    public sealed class GameMenu : MonoBehaviour
    {
        public GameSession session;
        public GameObject panel;
        public TMP_Text motionLabel;
        public Button close,motion,audioButton,language;
        Slider masterVolume,voiceVolume;
        TMP_Text masterCaption,voiceCaption,masterPercent,voicePercent;
        public bool IsOpen=>panel && panel.activeSelf;
        void Awake() {
            close.onClick.AddListener(Close);
            motion.onClick.AddListener(ToggleMotion);
            audioButton.onClick.AddListener(()=>{ session.ToggleMute(); Refresh(); });
            language.onClick.AddListener(()=>{ session.ToggleLanguage(); Refresh(); });
        }
        void Update() {
            if(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame) {
                if(IsOpen) Close(); else Open();
            }
        }
        public void Open() {
            if(Juice.StartupShowing || !session || session.Progress==null || (session.introduction && session.introduction.IsOpen)) return;
            session.tooltip.Hide(); session.audioService.Stop(); session.StopFeedback();
            if(session.journal) session.journal.Close();
            panel.SetActive(true); transform.SetAsLastSibling();
            Refresh();
        }
        public void Close() { if(panel) panel.SetActive(false); }
        void Refresh() {
            if(!masterVolume) BuildVolumeControls();
            masterVolume.SetValueWithoutNotify(session.Progress.masterVolume);
            voiceVolume.SetValueWithoutNotify(session.Progress.voiceVolume);
            masterCaption.text=Lang.T("Master volume"); voiceCaption.text=Lang.T("Voice volume");
            masterPercent.text=Mathf.RoundToInt(session.Progress.masterVolume*100)+"%";
            voicePercent.text=Mathf.RoundToInt(session.Progress.voiceVolume*100)+"%";
            motionLabel.text=session.Progress.reducedMotion ? "Motion: reduced" : "Motion: standard";
            audioButton.GetComponentInChildren<TMP_Text>().text=session.Progress.muted ? "Audio: off" : "Audio: on";
            language.GetComponentInChildren<TMP_Text>().text=session.Progress.english ? "Language: English" : "Language: Polish";
        }
        void ToggleMotion() { session.ToggleReducedMotion(); Refresh(); }

        void BuildVolumeControls() {
            var card=(RectTransform)close.transform.parent;
            card.sizeDelta=new Vector2(880,420);
            var title=card.Find("Title") as RectTransform;
            if(title) title.anchoredPosition=new Vector2(-60,165);
            ((RectTransform)close.transform).anchoredPosition=new Vector2(345,165);
            ((RectTransform)audioButton.transform).anchoredPosition=new Vector2(-290,85);
            ((RectTransform)language.transform).anchoredPosition=new Vector2(0,85);
            ((RectTransform)motion.transform).anchoredPosition=new Vector2(290,85);
            masterVolume=VolumeControl(card,"Master volume",-15,out masterCaption,out masterPercent);
            voiceVolume=VolumeControl(card,"Voice volume",-115,out voiceCaption,out voicePercent);
            masterVolume.onValueChanged.AddListener(value=> { session.SetMasterVolume(value); Refresh(); });
            voiceVolume.onValueChanged.AddListener(value=> { session.SetVoiceVolume(value); Refresh(); });
        }
        Slider VolumeControl(RectTransform parent,string name,float y,out TMP_Text caption,out TMP_Text percent) {
            caption=VolumeText(parent,name,new Vector2(-265,y),new Vector2(280,45));
            percent=VolumeText(parent,"",new Vector2(365,y),new Vector2(90,45));
            var root=VolumeRect(parent,name,new Vector2(90,y),new Vector2(400,44));
            var hit=root.gameObject.AddComponent<Image>(); hit.color=Color.clear;
            var track=VolumeRect(root,"Picture",Vector2.zero,new Vector2(400,14));
            var trackImage=track.gameObject.AddComponent<Image>(); trackImage.sprite=Look.Pill; trackImage.type=Image.Type.Sliced;
            trackImage.color=Look.Sand; trackImage.raycastTarget=false;
            var fillArea=VolumeRect(root,"Fill area",Vector2.zero,new Vector2(376,10));
            var fill=VolumeRect(fillArea,"Picture",Vector2.zero,Vector2.zero);
            fill.anchorMin=Vector2.zero; fill.anchorMax=Vector2.one;
            var fillImage=fill.gameObject.AddComponent<Image>(); fillImage.sprite=Look.Pill; fillImage.type=Image.Type.Sliced;
            fillImage.color=Look.Honey; fillImage.raycastTarget=false;
            // Slider stretches the handle vertically across its parent. Keep that parent
            // 28 units tall and add no extra height; the root retains its 44-unit hit area.
            var handleArea=VolumeRect(root,"Handle area",Vector2.zero,new Vector2(376,28));
            var handle=VolumeRect(handleArea,"Handle",Vector2.zero,new Vector2(28,0));
            var handleImage=handle.gameObject.AddComponent<Image>(); handleImage.sprite=Look.Disc(14); handleImage.color=Look.Honey;
            handleImage.preserveAspect=true;
            var slider=root.gameObject.AddComponent<Slider>(); slider.minValue=0; slider.maxValue=1;
            slider.fillRect=fill; slider.handleRect=handle; slider.targetGraphic=handleImage;
            slider.direction=Slider.Direction.LeftToRight;
            return slider;
        }
        static RectTransform VolumeRect(Transform parent,string name,Vector2 at,Vector2 size) {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false); rect.anchoredPosition=at; rect.sizeDelta=size; return rect;
        }
        TMP_Text VolumeText(Transform parent,string text,Vector2 at,Vector2 size) {
            var label=VolumeRect(parent,text,at,size).gameObject.AddComponent<TextMeshProUGUI>();
            label.font=motionLabel.font; label.fontSize=24; label.color=Look.Ink;
            label.alignment=TextAlignmentOptions.Center; label.text=text; label.raycastTarget=false; return label;
        }

    }
}
