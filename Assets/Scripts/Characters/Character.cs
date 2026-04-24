using System;
using AfterHours;
using UnityEngine;

[Serializable]
[CreateAssetMenu(fileName = "Character", menuName = "AfterHours/Character", order = 1)]
public class Character : ScriptableObject
{
    public string id;
    public string characterName;
    public string description;
    public string perks;

    public Sprite icon;

    public FPController characterController;

    [Header("Prefabs")]
    public GameObject prefab;
}

[System.Serializable]
public class CharacterBoolPair
{
    public Character character;
    public bool selected;
}

[System.Serializable]
public class CharacterGameObjectPair
{
    public Character character;
    public GameObject go;
}
