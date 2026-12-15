using LyricMotion.Mode_Enum;
using System.Numerics;
using Vortice.Direct2D1;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;

namespace LyricMotion
{
    internal partial class LyricMotionEffectProcessor : IVideoEffectProcessor
    {
        private readonly IGraphicsDevicesAndContext devices;
        readonly LyricMotionEffect item;
        ID2D1Image? input;

        ID2D1CommandList? commandList;
        public ID2D1Image Output => commandList ?? input ?? throw new NullReferenceException(nameof(input) + " is null");

        public LyricMotionEffectProcessor(IGraphicsDevicesAndContext devices, LyricMotionEffect item)
        {
            this.devices = devices;
            this.item = item;
        }

        public DrawDescription Update(EffectDescription effectDescription)
        {
            commandList?.Dispose();
            commandList = null;

            var drawDesc = effectDescription.DrawDescription;
            if (input == null || item.PlayTime <= 0)
                return drawDesc;

            var frame = effectDescription.ItemPosition.Frame;
            var length = effectDescription.ItemDuration.Frame;
            var fps = effectDescription.FPS;

            var textIndex = effectDescription.InputIndex;
            var inputCount = Math.Max(1, effectDescription.InputCount);
            var seedOffset = (int)Math.Floor(item.Offset.GetValue(frame, length, fps));
            var mutualOffset = (int)Math.Floor(item.Mutual_Offset.GetValue(frame, length, fps));

            double timePos = (double)frame / fps;
            double totalTime = (double)length / fps;

            double delay = Math.Max(0.0, item.CharDelay);
            double charOrder = delay > 0.0
                ? ComputeStaggerOrder(textIndex, inputCount, seedOffset)
                : textIndex;

            double enterStart = charOrder * delay;
            double enterEnd = enterStart + item.PlayTime;
            double exitEnd = totalTime - (inputCount - 1 - charOrder) * delay;
            double exitStart = exitEnd - item.PlayTime;

            if (delay > 0.0 && ((item.EffectEnter && timePos < enterStart) || (item.EffectExit && timePos > exitEnd)))
                return drawDesc with { Opacity = 0.0 };

            bool isEnter = item.EffectEnter && timePos <= enterEnd;
            bool isExit = item.EffectExit && timePos >= exitStart;

            if (isEnter && isExit)
            {
                if (timePos < (enterStart + exitEnd) / 2.0)
                    isExit = false;
                else
                    isEnter = false;
            }

            if (!isEnter && !isExit)
                return drawDesc;

            long playFrames = Math.Max(1, (long)Math.Round(item.PlayTime * fps));
            double localTime = isEnter ? timePos - enterStart : exitEnd - timePos;
            double unsignedRate = ComputeUnsignedRate(localTime, playFrames, fps);
            double easingRate = isEnter ? unsignedRate : unsignedRate * (item.Same_Direction ? -1 : 1);

            double x = 0.0;
            double y = 0.0;
            if (item.MotionMode is MotionMode.Move or MotionMode.Both)
            {
                var (xDir, yDir) = ResolveDirectionVector(textIndex, seedOffset, mutualOffset, frame, length, fps);
                double distance = item.Distance.GetValue(frame, length, fps);
                x = xDir * easingRate * distance;
                y = yDir * easingRate * distance;
            }

            var (scaleX, scaleY, directionalScaleAngle) = item.MotionMode is MotionMode.Scale or MotionMode.Both
                ? ComputeScale(textIndex, seedOffset, mutualOffset, frame, length, fps, unsignedRate)
                : (1.0, 1.0, (double?)null);

            // 角度指定の拡大でも軸平行（0°/90°/180°等）または等倍なら CommandList を生成せず高速処理
            if (directionalScaleAngle.HasValue)
            {
                if (Math.Abs(scaleX - 1.0) < 1e-5)
                {
                    scaleX = 1.0;
                    scaleY = 1.0;
                    directionalScaleAngle = null;
                }
                else
                {
                    double rad = directionalScaleAngle.Value * (Math.PI / 180.0);
                    if (Math.Abs(Math.Sin(rad)) < 1e-5)
                    {
                        scaleY = 1.0;
                        directionalScaleAngle = null;
                    }
                    else if (Math.Abs(Math.Cos(rad)) < 1e-5)
                    {
                        (scaleX, scaleY) = (1.0, scaleX);
                        directionalScaleAngle = null;
                    }
                }
            }

            double opacityMul = ComputeOpacity(frame, length, fps, unsignedRate);

            if (item.FixSize || directionalScaleAngle.HasValue)
            {
                RenderTransformedCommandList(x, y, scaleX, scaleY, directionalScaleAngle);

                if (item.FixSize)
                    return drawDesc with { Opacity = drawDesc.Opacity * opacityMul };

                return drawDesc with
                {
                    Draw = new(drawDesc.Draw.X + (float)x, drawDesc.Draw.Y + (float)y, drawDesc.Draw.Z),
                    Opacity = drawDesc.Opacity * opacityMul
                };
            }

            return drawDesc with
            {
                Draw = new(drawDesc.Draw.X + (float)x, drawDesc.Draw.Y + (float)y, drawDesc.Draw.Z),
                Zoom = new(drawDesc.Zoom.X * (float)scaleX, drawDesc.Zoom.Y * (float)scaleY),
                Opacity = drawDesc.Opacity * opacityMul
            };
        }

        private void RenderTransformedCommandList(double x, double y, double scaleX, double scaleY, double? directionalScaleAngle)
        {
            var dc = devices.DeviceContext;
            var oldTarget = dc.Target;

            commandList = dc.CreateCommandList();
            dc.Target = commandList;
            dc.BeginDraw();
            dc.Clear(null);

            var bounds = dc.GetImageLocalBounds(input!);
            var center = new Vector2((bounds.Left + bounds.Right) * 0.5f, (bounds.Top + bounds.Bottom) * 0.5f);

            Matrix3x2 scaleMatrix;
            if (directionalScaleAngle.HasValue)
            {
                float rad = (float)(directionalScaleAngle.Value * (Math.PI / 180.0));
                scaleMatrix =
                    Matrix3x2.CreateRotation(-rad, center) *
                    Matrix3x2.CreateScale((float)scaleX, 1.0f, center) *
                    Matrix3x2.CreateRotation(rad, center);
            }
            else
            {
                scaleMatrix = Matrix3x2.CreateScale((float)scaleX, (float)scaleY, center);
            }

            if (item.FixSize)
            {
                using var layer = dc.CreateLayer();
                dc.PushLayer(new LayerParameters1
                {
                    ContentBounds = bounds,
                    MaskAntialiasMode = AntialiasMode.PerPrimitive,
                    Opacity = 1.0f,
                    LayerOptions = LayerOptions1.None,
                }, layer);

                dc.Transform = scaleMatrix * Matrix3x2.CreateTranslation((float)x, (float)y);
                dc.DrawImage(input!);
                dc.Transform = Matrix3x2.Identity;

                dc.PopLayer();
            }
            else
            {
                dc.Transform = scaleMatrix;
                dc.DrawImage(input!);
                dc.Transform = Matrix3x2.Identity;
            }

            dc.EndDraw();
            commandList.Close();
            dc.Target = oldTarget;
        }

        private double ComputeUnsignedRate(double localTime, long playFrames, int fps)
        {
            if (item.EasingSetting == EasingSetting.Default)
            {
                double rate = Math.Clamp(localTime / item.PlayTime, 0, 1);
                return 1.0 - Easing.GetValue(item.EasingType, item.EasingMode, rate);
            }

            long currentFrame = Math.Clamp((long)Math.Round(localTime * fps), 0, playFrames);
            return 1.0 - item.CustomEasing.GetValue(currentFrame, playFrames, fps) / 100.0;
        }

        private (double xDir, double yDir) ResolveDirectionVector(int textIndex, int seedOffset, int mutualOffset, int frame, int length, int fps)
        {
            var mode = item.DirectionMode;
            if (mode == DirectionMode.Angle)
            {
                double angleDeg = item.Angle.GetValue(frame, length, fps);
                if (item.Bidirectional && PickBinaryChoice(textIndex, seedOffset, mutualOffset, channel: 0) == 1)
                    angleDeg += 180.0;

                double rad = angleDeg * (Math.PI / 180.0);
                return (Math.Cos(rad), Math.Sin(rad));
            }

            if (mode == DirectionMode.RandomAngle)
            {
                double angleDeg = ResolveAngleInRange(
                    item.MinAngle.GetValue(frame, length, fps),
                    item.MaxAngle.GetValue(frame, length, fps),
                    textIndex, seedOffset, mutualOffset, channel: 0);

                if (item.Bidirectional && PickBinaryChoice(textIndex, seedOffset, mutualOffset, channel: 4) == 1)
                    angleDeg += 180.0;

                double rad = angleDeg * (Math.PI / 180.0);
                return (Math.Cos(rad), Math.Sin(rad));
            }

            bool dx = mode is DirectionMode.Both or DirectionMode.Horizontal;
            bool dy = mode is DirectionMode.Both or DirectionMode.Vertical;
            int count = (dx ? 1 : 0) + (dy ? 1 : 0);
            if (item.Bidirectional)
                count *= 2;

            int index = item.Enum_Mode == DisplayMode.Random
                ? HashIndex(textIndex, seedOffset, channel: 0, count)
                : ((textIndex + 1 + mutualOffset) % count + count) % count;

            if (dx && dy)
            {
                return item.Bidirectional
                    ? index switch { 0 => (1, 0), 1 => (-1, 0), 2 => (0, 1), _ => (0, -1) }
                    : index == 0 ? (1, 0) : (0, 1);
            }

            double sign = item.Bidirectional && index == 1 ? -1.0 : 1.0;
            return dx ? (sign, 0.0) : (0.0, sign);
        }

        private (double scaleX, double scaleY, double? directionalAngleDeg) ComputeScale(int textIndex, int seedOffset, int mutualOffset, int frame, int length, int fps, double unsignedRate)
        {
            double target = item.Scale.GetValue(frame, length, fps) / 100.0;

            double randomWidth = item.ScaleRandom.GetValue(frame, length, fps) / 100.0;
            if (randomWidth > 0.0)
            {
                target = Math.Max(0.0, target + (HashUnit(textIndex, seedOffset, channel: 1) - 0.5) * randomWidth);
            }

            double s = Math.Max(0.0, 1.0 + (target - 1.0) * unsignedRate);

            return item.ScaleDirectionMode switch
            {
                ScaleDirectionMode.Horizontal => (s, 1.0, null),
                ScaleDirectionMode.Vertical => (1.0, s, null),
                ScaleDirectionMode.RandomXY => PickBinaryChoice(textIndex, seedOffset, mutualOffset, channel: 2) == 0
                    ? (s, 1.0, null)
                    : (1.0, s, null),
                ScaleDirectionMode.Angle => (s, 1.0, item.ScaleAngle.GetValue(frame, length, fps)),
                ScaleDirectionMode.RandomAngle => (s, 1.0, ResolveAngleInRange(
                    item.ScaleMinAngle.GetValue(frame, length, fps),
                    item.ScaleMaxAngle.GetValue(frame, length, fps),
                    textIndex, seedOffset, mutualOffset, channel: 2)),
                _ => (s, s, null),
            };
        }

        private double ResolveAngleInRange(double minA, double maxA, int textIndex, int seedOffset, int mutualOffset, int channel)
        {
            if (minA > maxA)
                (minA, maxA) = (maxA, minA);

            double t = item.Enum_Mode == DisplayMode.Random
                ? HashUnit(textIndex, seedOffset, channel)
                : (Math.Abs(textIndex + mutualOffset) % 8) / 7.0;

            return minA + (maxA - minA) * t;
        }

        private double ComputeOpacity(int frame, int length, int fps, double unsignedRate)
        {
            if (!item.EnableFade)
                return 1.0;

            double targetOpacity = Math.Clamp(item.FadeOpacity.GetValue(frame, length, fps) / 100.0, 0.0, 1.0);
            return Math.Clamp(1.0 + (targetOpacity - 1.0) * unsignedRate, 0.0, 1.0);
        }

        private double ComputeStaggerOrder(int textIndex, int inputCount, int seedOffset)
        {
            return item.StaggerOrder switch
            {
                StaggerOrder.FromEnd => inputCount - 1 - textIndex,
                StaggerOrder.Random => HashUnit(textIndex, seedOffset, channel: 3) * Math.Max(0, inputCount - 1),
                _ => textIndex,
            };
        }

        private int PickBinaryChoice(int textIndex, int seedOffset, int mutualOffset, int channel)
        {
            return item.Enum_Mode == DisplayMode.Random
                ? (int)(HashUInt(textIndex, seedOffset, channel) & 1u)
                : Math.Abs(textIndex + mutualOffset) & 1;
        }

        private static uint HashUInt(int textIndex, int seedOffset, int channel)
        {
            unchecked
            {
                uint h = (uint)textIndex * 0x9E3779B1u ^ (uint)seedOffset * 0x85EBCA77u ^ (uint)channel * 0xC2B2AE3Du;
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return h;
            }
        }

        private static double HashUnit(int textIndex, int seedOffset, int channel)
            => (HashUInt(textIndex, seedOffset, channel) >> 8) * (1.0 / (1u << 24));

        private static int HashIndex(int textIndex, int seedOffset, int channel, int count)
            => (int)(HashUInt(textIndex, seedOffset, channel) % (uint)count);


        public void ClearInput()
        {
            commandList?.Dispose();
            commandList = null;
            input = null;
        }

        public void SetInput(ID2D1Image? input)
        {
            this.input = input;
        }

        public void Dispose()
        {
            commandList?.Dispose();
        }
    }

}
