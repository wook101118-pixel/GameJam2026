using UnityEngine;

// Stats shared by every ant of one kind. Add an asset to make a new kind.
[CreateAssetMenu(fileName = "AntData", menuName = "DataBase/AntData")]
public class AntData : ScriptableObject
{
    [SerializeField, Min(0.1f)]
    private float moveSpeed = 3.5f;
    [SerializeField, Min(0.1f), Tooltip("Durability removed per second")]
    private float digPower = 20f;

    public float MoveSpeed => moveSpeed;
    public float DigPower => digPower;
}
