using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "PersonalEquipDatabase", menuName = "Game/PersonalEquipDatabase")]
public class PersonalEquipDatabase : ScriptableObject
{
    public List<PersonalEquipData> AllEquips;
    public PersonalEquipData GetEquipById(int id)
    {
        return AllEquips.Find(e => e.ID == id);
    }
} 