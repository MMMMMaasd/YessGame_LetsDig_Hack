using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "PersonalYardDecorDatabase", menuName = "Game/PersonalYardDecorDatabase")]
public class PersonalYardDecorDatabase : ScriptableObject
{
    public List<PersonalYardDecorData> AllDecors;
    public PersonalYardDecorData GetDecorById(int id)
    {
        return AllDecors.Find(d => d.ID == id);
    }
} 