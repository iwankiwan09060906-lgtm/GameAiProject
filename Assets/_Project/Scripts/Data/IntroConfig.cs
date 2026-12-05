using System;
using UnityEngine;

namespace GameAi
{
    // intro.json: 처음 메인 메뉴에 들어올 때 한 번 보이는 인트로(그림 전환 + 아래 자막). 그림은 Resources/Intro/<image>
    [Serializable]
    public class IntroConfig
    {
        public float slide_s = 1.7f;
        public float fade_s = 0.4f;
        public float zoom = 1.06f;
        public IntroSlide[] slides = new IntroSlide[0];

        // t초에 보일 장면 번호. 모든 장면이 끝났으면 slides.Length
        public int SlideAt(float t)
        {
            if (slide_s <= 0f) return slides.Length;
            return Mathf.Clamp(Mathf.FloorToInt(t / slide_s), 0, slides.Length);
        }
    }

    [Serializable]
    public class IntroSlide
    {
        public string image = "";
        public string text = "";
    }
}
