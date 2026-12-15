using System.ComponentModel.DataAnnotations;

namespace LyricMotion.Mode_Enum
{
    public enum DisplayMode
    {
        [Display(Name = "ランダム", Description = "ランダムの方向からアニメーション")]
        Random = 1,

        [Display(Name = "交互", Description = "交互の方向からアニメーション")]
        Mutual = 2,
    }

    public enum EasingSetting
    {
        [Display(Name = "デフォルト", Description = "プリセットの種類・加減速でイージングを指定")]
        Default = 1,

        [Display(Name = "アニメーション", Description = "アニメーションスライダーでイージングを指定")]
        Animation = 2,
    }

    public enum MotionMode
    {
        [Display(Name = "移動", Description = "移動しながら登場退場")]
        Move = 0,

        [Display(Name = "拡大縮小", Description = "拡大縮小しながら登場退場")]
        Scale = 1,

        [Display(Name = "移動＋拡大縮小", Description = "移動と拡大縮小を組み合わせて登場退場")]
        Both = 2,
    }

    public enum DirectionMode
    {
        [Display(Name = "上下左右", Description = "上下左右の4方向（X/Y方向）から移動")]
        Both = 0,

        [Display(Name = "左右のみ", Description = "左右（水平方向）のみから移動")]
        Horizontal = 1,

        [Display(Name = "上下のみ", Description = "上下（垂直方向）のみから移動")]
        Vertical = 2,

        [Display(Name = "角度指定", Description = "指定した角度の方向から移動")]
        Angle = 3,

        [Display(Name = "角度ランダム", Description = "指定した角度範囲からランダムな方向で移動")]
        RandomAngle = 4,
    }

    public enum ScaleDirectionMode
    {
        [Display(Name = "全方向（均等）", Description = "縦横均等に拡大縮小")]
        Uniform = 0,

        [Display(Name = "左右のみ", Description = "左右（水平方向）のみ拡大縮小")]
        Horizontal = 1,

        [Display(Name = "上下のみ", Description = "上下（垂直方向）のみ拡大縮小")]
        Vertical = 2,

        [Display(Name = "上下・左右", Description = "文字ごとに上下のみ・左右のみを切り替えて拡大縮小")]
        RandomXY = 3,

        [Display(Name = "角度指定", Description = "指定した角度の方向に拡大縮小（文字自体は回転しません）")]
        Angle = 4,

        [Display(Name = "角度ランダム", Description = "指定した角度範囲からランダムな方向に拡大縮小（文字自体は回転しません）")]
        RandomAngle = 5,
    }

    public enum StaggerOrder
    {
        [Display(Name = "先頭から", Description = "先頭の文字から順にアニメーション")]
        FromStart = 0,

        [Display(Name = "末尾から", Description = "末尾の文字から順にアニメーション")]
        FromEnd = 1,

        [Display(Name = "ランダム", Description = "ランダムな順番でアニメーション")]
        Random = 2,
    }
}
