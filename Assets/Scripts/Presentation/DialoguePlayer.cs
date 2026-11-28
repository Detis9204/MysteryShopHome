// 대사 연출(02 표현 계층, 08 대화창, 2026-11-28): 대사가 한 자씩 나오고, 대화창을 누르면 다 보인다.
// 시간은 부르는 쪽이 넘긴다(테스트에서 시계를 마음대로 돌리려고). 화면을 다시 그려도 같은 대사면 이어서 나온다.
namespace MysteryShop.Presentation
{
    public class DialoguePlayer
    {
        string text;
        double startedAt;
        bool completed;

        // 초당 글자 수. 0 이하면 한꺼번에 보인다. [조정값] balance.json presentation.textSpeed
        public double CharsPerSecond = 40;

        // 지금 보여 줄 앞부분. 새 대사면 now부터 다시 센다.
        public string Visible(string full, double now)
        {
            if (full == null) return "";
            if (full != text)
            {
                text = full;
                startedAt = now;
                completed = false;
            }
            if (completed || CharsPerSecond <= 0) return full;
            int count = (int)((now - startedAt) * CharsPerSecond);
            if (count >= full.Length)
            {
                completed = true;
                return full;
            }
            return full.Substring(0, System.Math.Max(0, count));
        }

        public bool IsDone(string full) => full == text && (completed || CharsPerSecond <= 0);

        // 대화창을 누르면 바로 다 보인다
        public void Complete(string full)
        {
            text = full;
            completed = true;
        }
    }
}
