using System;
using UnityEngine;

// One quiz question about a street (GDD 5.x), with the Memory Card page it unlocks.
[Serializable]
public class QuizQuestion
{
    public string code;
    [TextArea] public string prompt;
    public string[] answers = new string[3];
    public int correct;
    [TextArea(3, 8)] public string page;
    [Tooltip("The customer's lead-in before the question, and praise after a right answer (GDD 5.x).")]
    [TextArea] public string lead;
    [TextArea] public string praise;
}

// A street orders are delivered to (GDD 5.x), with its quiz questions; each question's page belongs to the street's
// Memory Card. Its key is area + street, so a street of the same name in another area is a different card.
[CreateAssetMenu(menuName = "Chạy Đơn/Street")]
public class StreetData : ScriptableObject
{
    [Tooltip("Area (map) the street belongs to, e.g. Quận 1.")]
    public string area;
    public string streetName;
    [Tooltip("House numbers used for addresses on this street.")]
    public Vector2Int houseNumbers = new Vector2Int(1, 200);
    [Tooltip("Regular customer on this street (GDD 5.x), e.g. Cô Lan.")]
    public string customer;
    public QuizQuestion[] questions;
    [Tooltip("Front of the street's Memory Card: a scene of the street (rendered by Tools/Blender/tao_the_ky_uc.py).")]
    public Sprite picture;

    public string Key => $"{area}/{streetName}";
}
