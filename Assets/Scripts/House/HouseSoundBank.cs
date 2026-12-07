using UnityEngine;

namespace Majungbul.House
{
    /// <summary>
    /// 파일로 넣은 소리(Assets/Audio/Sfx·Ambience·Music)를 id(확장자를 뺀 파일 이름)로 찾는다.
    /// 목록은 씬 빌더(Majungbul ▸ Build House Prototype)가 채운다. 손으로 고치지 않는다.
    /// id에 맞는 파일이 없으면 null을 돌려주고, 부른 쪽(HouseFlow)이 코드로 만든 소리(HouseAudio)를 대신 쓴다.
    /// id 목록은 docs/audio-plan.md 4·5절.
    /// </summary>
    public class HouseSoundBank : MonoBehaviour
    {
        [SerializeField] string[] ids = new string[0];
        [SerializeField] AudioClip[] clips = new AudioClip[0];

        public int Count => Mathf.Min(ids.Length, clips.Length);

        public AudioClip Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            int n = Count;
            for (int i = 0; i < n; i++)
                if (ids[i] == id) return clips[i];
            return null;
        }
    }
}
