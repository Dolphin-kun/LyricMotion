using LyricMotion.Mode_Enum;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Exo;
using YukkuriMovieMaker.ItemEditor.CustomVisibilityAttributes;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin.Effects;

namespace LyricMotion
{
    [VideoEffect("リリックモーションしながら登場退場", [VideoEffectCategories.Transition], ["リリックモーション", "Lyric Motion", "ririkku"], IsAviUtlSupported = false)]
    internal class LyricMotionEffect : VideoEffectBase
    {
        public override string Label
        {
            get
            {
                if (EffectEnter && !EffectExit)
                    return "リリックモーションしながら登場";
                if (!EffectEnter && EffectExit)
                    return "リリックモーションしながら退場";
                if (!EffectEnter && !EffectExit)
                    return "リリックモーションしながら";
                return "リリックモーションしながら登場退場";
            }
        }

        [Display(GroupName = "登場退場", Name = "登場時", Description = "アイテムが登場する際にエフェクトを適用する")]
        [ToggleSlider]
        public bool EffectEnter
        {
            get => effectEnter;
            set => Set(ref effectEnter, value, nameof(EffectEnter), nameof(Label));
        }
        bool effectEnter = true;

        [Display(GroupName = "登場退場", Name = "退場時", Description = "アイテムが退場する際にエフェクトを適用する")]
        [ToggleSlider]
        public bool EffectExit
        {
            get => effectExit;
            set => Set(ref effectExit, value, nameof(EffectExit), nameof(Label));
        }
        bool effectExit = true;


        [Display(GroupName = "登場退場", Name = "登場方式", Description = "移動しながら・拡大縮小しながら、または両方を切り替え")]
        [EnumComboBox]
        public MotionMode MotionMode { get => motionMode; set => Set(ref motionMode, value); }
        MotionMode motionMode = MotionMode.Move;

        [Display(GroupName = "登場退場", Name = "効果時間", Description = "エフェクトが再生される秒数")]
        [TextBoxSlider("F2", "秒", 0, 0.5)]
        [DefaultValue(0d)]
        [Range(0, 99999d)]
        public double PlayTime { get => time; set => Set(ref time, value); }
        double time = 0.30;

        [Display(GroupName = "登場退場", Name = "イージング", Description = "イージングの指定方法")]
        [EnumComboBox]
        public EasingSetting EasingSetting { get => easingSetting; set => Set(ref easingSetting, value); }
        EasingSetting easingSetting = EasingSetting.Default;

        [Display(GroupName = "登場退場", Name = "種類", Description = "アニメーションの種類")]
        [EnumComboBox]
        [ShowPropertyEditorWhen(nameof(EasingSetting), EasingSetting.Default)]
        public EasingType EasingType { get => easingType; set => Set(ref easingType, value); }
        EasingType easingType = EasingType.Expo;

        [Display(GroupName = "登場退場", Name = "加減速", Description = "アニメーションの加減速")]
        [EnumComboBox]
        [ShowPropertyEditorWhen(nameof(EasingSetting), EasingSetting.Default)]
        public EasingMode EasingMode { get => easingMode; set => Set(ref easingMode, value); }
        EasingMode easingMode = EasingMode.Out;

        [Display(GroupName = "登場退場", Name = "進行度", Description = "アニメーション進行度")]
        [AnimationSlider("F1", "%", -100.0, 100.0)]
        [ShowPropertyEditorWhen(nameof(EasingSetting), EasingSetting.Animation)]
        public Animation CustomEasing { get; } = new Animation(0.0, -99999.0, 99999.0) { AnimationType = AnimationType.Elastic_Out };

        [Display(GroupName = "移動設定", Name = "距離", Description = "移動する距離")]
        [AnimationSlider("F1", "px", -100.0, 100.0)]
        public Animation Distance { get; } = new Animation(100.0, -99999.0, 99999.0);

        [Display(GroupName = "移動設定", Name = "方向モード", Description = "テキストが移動する方向のモード")]
        [EnumComboBox]
        public DirectionMode DirectionMode { get => directionMode; set => Set(ref directionMode, value); }
        DirectionMode directionMode = DirectionMode.Both;

        [Display(GroupName = "移動設定", Name = "角度", Description = "移動する角度")]
        [AnimationSlider("F1", "°", -360.0, 360.0)]
        [ShowPropertyEditorWhen(nameof(DirectionMode), DirectionMode.Angle)]
        public Animation Angle { get; } = new Animation(0.0, -99999.0, 99999.0);

        [Display(GroupName = "移動設定", Name = "最小角度", Description = "ランダム角度の最小値")]
        [AnimationSlider("F1", "°", -360.0, 360.0)]
        [ShowPropertyEditorWhen(nameof(DirectionMode), DirectionMode.RandomAngle)]
        public Animation MinAngle { get; } = new Animation(0.0, -99999.0, 99999.0);

        [Display(GroupName = "移動設定", Name = "最大角度", Description = "ランダム角度の最大値")]
        [AnimationSlider("F1", "°", -360.0, 360.0)]
        [ShowPropertyEditorWhen(nameof(DirectionMode), DirectionMode.RandomAngle)]
        public Animation MaxAngle { get; } = new Animation(360.0, -99999.0, 99999.0);

        [Display(GroupName = "移動設定", Name = "双方向", Description = "指定方向のプラス・マイナス双方向からアニメーションする")]
        [ToggleSlider]
        public bool Bidirectional { get => bidirectional; set => Set(ref bidirectional, value); }
        bool bidirectional = true;

        [Display(GroupName = "移動設定", Name = "同一方向", Description = "退場時に登場時とは反対（継続）方向にアニメーションする")]
        [ToggleSlider]
        public bool Same_Direction { get => same_Direction; set => Set(ref same_Direction, value); }
        bool same_Direction = false;

        [Display(GroupName = "拡大縮小設定", Name = "拡大率", Description = "登場開始時・退場終了時の拡大率")]
        [AnimationSlider("F1", "%", 0.0, 300.0)]
        public Animation Scale { get; } = new Animation(0.0, 0.0, 10000.0);

        [Display(GroupName = "拡大縮小設定", Name = "拡大方向", Description = "拡大縮小を適用する方向・角度")]
        [EnumComboBox]
        public ScaleDirectionMode ScaleDirectionMode { get => scaleDirectionMode; set => Set(ref scaleDirectionMode, value); }
        ScaleDirectionMode scaleDirectionMode = ScaleDirectionMode.Uniform;

        [Display(GroupName = "拡大縮小設定", Name = "拡大角度", Description = "拡大縮小を行う軸の角度（文字自体は回転しません）")]
        [AnimationSlider("F1", "°", -360.0, 360.0)]
        [ShowPropertyEditorWhen(nameof(ScaleDirectionMode), ScaleDirectionMode.Angle)]
        public Animation ScaleAngle { get; } = new Animation(0.0, -99999.0, 99999.0);

        [Display(GroupName = "拡大縮小設定", Name = "最小角度", Description = "拡大角度ランダムの最小値")]
        [AnimationSlider("F1", "°", -360.0, 360.0)]
        [ShowPropertyEditorWhen(nameof(ScaleDirectionMode), ScaleDirectionMode.RandomAngle)]
        public Animation ScaleMinAngle { get; } = new Animation(0.0, -99999.0, 99999.0);

        [Display(GroupName = "拡大縮小設定", Name = "最大角度", Description = "拡大角度ランダムの最大値")]
        [AnimationSlider("F1", "°", -360.0, 360.0)]
        [ShowPropertyEditorWhen(nameof(ScaleDirectionMode), ScaleDirectionMode.RandomAngle)]
        public Animation ScaleMaxAngle { get; } = new Animation(360.0, -99999.0, 99999.0);

        [Display(GroupName = "拡大縮小設定", Name = "ランダム幅", Description = "文字ごとに拡大率をランダムにばらつかせる幅")]
        [AnimationSlider("F1", "%", 0.0, 200.0)]
        public Animation ScaleRandom { get; } = new Animation(0.0, 0.0, 10000.0);

        [Display(GroupName = "フェード", Name = "フェード", Description = "登場・退場時に透明度アニメーションを適用する")]
        [ToggleSlider]
        public bool EnableFade { get => enableFade; set => Set(ref enableFade, value); }
        bool enableFade = false;

        [Display(GroupName = "フェード", Name = "開始/終了透明度", Description = "登場開始時・退場終了時の透明度")]
        [AnimationSlider("F1", "%", 0.0, 100.0)]
        [ShowPropertyEditorWhen(nameof(EnableFade), true)]
        public Animation FadeOpacity { get; } = new Animation(0.0, 0.0, 100.0);

        [Display(GroupName = "アニメーション詳細", Name = "文字ずらし", Description = "文字ごとのアニメーション開始遅延時間")]
        [TextBoxSlider("F2", "秒", 0, 0.2)]
        [DefaultValue(0d)]
        [Range(0, 99999d)]
        public double CharDelay { get => charDelay; set => Set(ref charDelay, value); }
        double charDelay = 0.0;

        [Display(GroupName = "アニメーション詳細", Name = "ずらし順", Description = "文字ずらしを適用する順番")]
        [EnumComboBox]
        public StaggerOrder StaggerOrder { get => staggerOrder; set => Set(ref staggerOrder, value); }
        StaggerOrder staggerOrder = StaggerOrder.FromStart;

        [Display(GroupName = "アニメーション詳細", Name = "サイズを固定", Description = "サイズを固定")]
        [ToggleSlider]
        public bool FixSize { get => fixSize; set => Set(ref fixSize, value); }
        bool fixSize = false;

        [Display(GroupName = "アニメーション詳細", Name = "表示方法", Description = "テキストの表示方法")]
        [EnumComboBox]
        public DisplayMode Enum_Mode { get => mode; set => Set(ref mode, value); }
        DisplayMode mode = DisplayMode.Random;

        [Display(GroupName = "アニメーション詳細", Name = "シード", Description = "シード値")]
        [AnimationSlider("F0", "", 0, 10)]
        [ShowPropertyEditorWhen(nameof(Enum_Mode), DisplayMode.Random)]
        public Animation Offset { get; } = new Animation(0, 0, 1000);

        [Display(GroupName = "アニメーション詳細", Name = "オフセット", Description = "オフセット")]
        [AnimationSlider("F0", "", 0, 10)]
        [ShowPropertyEditorWhen(nameof(Enum_Mode), DisplayMode.Mutual)]
        public Animation Mutual_Offset { get; } = new Animation(0, 0, 1000);


        public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription)
        {
            return [];
        }

        public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices)
        {
            return new LyricMotionEffectProcessor(devices, this);
        }

        protected override IEnumerable<IAnimatable> GetAnimatables() =>
            [Distance, Angle, MinAngle, MaxAngle, Scale, ScaleAngle, ScaleMinAngle, ScaleMaxAngle, ScaleRandom, FadeOpacity, Offset, Mutual_Offset, CustomEasing];
    }
}
