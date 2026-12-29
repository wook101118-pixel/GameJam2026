using UnityEngine;

// A shot that follows its target and hurts it on arrival.
public class Projectile : MonoBehaviour
{
    [SerializeField, Min(1f)]
    private float speed = 30f;

    private Health target;
    private float  damage;

    public void Shoot(Vector3 from, Health at, float shotDamage)
    {
        Projectile shot = Instantiate(this, from, Quaternion.identity);
        shot.target = at;
        shot.damage = shotDamage;
    }

    private void Update()
    {
        if (!target)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 goal = target.transform.position;
        transform.position = Vector3.MoveTowards(transform.position, goal, speed * Time.deltaTime);
        if (transform.position != goal) return;

        target.TakeDamage(damage);
        Destroy(gameObject);
    }
}
