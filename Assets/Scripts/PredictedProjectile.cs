using UnityEngine;

public class PredictedProjectile : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    [SerializeField] private float speed = 10.0f;
    [SerializeField] private float lifeTime = 2f;
    private float despawnTime;
    void Start()
    {
     despawnTime = Time.time + lifeTime;   
    }

    // Update is called once per frame
    void Update()
    {
        transform.position = transform.right * speed * Time.deltaTime;

        if (Time.time >= despawnTime)
        {
            Destroy(gameObject);
        }
    }
}
