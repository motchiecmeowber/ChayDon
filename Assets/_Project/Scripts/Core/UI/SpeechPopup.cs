using TMPro;
using UnityEngine;

// A speech bubble at the bottom of the screen (shop owner, customer): name and line, no buttons; tapping skips.
public class SpeechPopup : MonoBehaviour
{
    public TMP_Text speaker;
    public TMP_Text line;

    public void Fill(string who, string text)
    {
        speaker.text = who;
        line.text = $"“{text}”";
    }
}
