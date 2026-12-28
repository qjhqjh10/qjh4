// BoosterNativePocWindowEvents.cs — 挂在原生开包窗根上的最小 AnimationEvent 接收器（PoC）。
// 原版 `Booster Window Open` / `Booster Window Close` 的 legacy AnimationEvent 按方法名打在同一 GameObject 的脚本上；
// 原生骨架已被剥掉原 `BoosterPackOpenWindow` MB，这里只把事件转交给 `BoosterNativePocHost`，不写任何第二份播放逻辑。
using UnityEngine;

namespace CardPresentation
{
    public class BoosterNativePocWindowEvents : MonoBehaviour
    {
        [System.NonSerialized] public BoosterNativePocHost host;

        public void AnimationEndEvent()
        {
            if (host != null) host.OnAnimationEvent("AnimationEndEvent");
        }

        public void CloseAnimaFinishEvent()
        {
            if (host != null) host.OnAnimationEvent("CloseAnimaFinishEvent");
        }
    }
}
