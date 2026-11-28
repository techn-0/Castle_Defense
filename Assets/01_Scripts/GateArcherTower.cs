using UnityEngine;

public class GateArcherTower : MonoBehaviour
{
    [SerializeField] Projectile arrowPrefab;
    [SerializeField] float range = 4.2f;
    [SerializeField] float attackInterval = 0.16f;

    float nextShot;

    void Update()
    {
        if (!GameManager.I.IsPlaying || Time.timeScale == 0f || Time.time < nextShot) return;

        Vector2 origin = transform.position;
        Vector2 aim = Vector2.zero;
        float nearest = range * range;
        foreach (var enemy in Enemy.All)
        {
            var offset = (Vector2)enemy.transform.position - origin;
            float distance = offset.sqrMagnitude;
            if (distance >= nearest) continue;
            nearest = distance;
            aim = offset;
        }

        if (nearest >= range * range) return;
        var arrow = Instantiate(arrowPrefab, transform.position, Quaternion.identity);
        arrow.Init(aim.sqrMagnitude > 0.0001f ? aim : Vector2.up, 20f, 2, pierceCount: 2);
        nextShot = Time.time + attackInterval;
    }
}
