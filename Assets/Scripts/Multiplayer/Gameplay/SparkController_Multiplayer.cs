using UnityEngine;
using System.Collections;
using Mirror;

/// <summary>
/// SparkController_Multiplayer script // Every player reports the crashes of the own car,
/// because only there it is moved by physics
/// </summary>
public class SparkController_Multiplayer : NetworkBehaviour
{
    private const float SecondsBetweenReports = 0.1f;

    private ObjectPool _sparkPool;
    private float _lastReport;

    private void Awake()
    {
        GameObject poolObject = GameObject.FindGameObjectWithTag("SparkPool");
        if (poolObject != null) _sparkPool = poolObject.GetComponent<ObjectPool>();
        if (_sparkPool == null) Debug.LogError("No ObjectPool found with the 'SparkPool' tag.");
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isLocalPlayer) return;

        Vector2 position = collision.GetContact(0).point;
        ShowSpark(position);

        if (Time.time < _lastReport + SecondsBetweenReports) return;
        _lastReport = Time.time;
        CmdReportCollision(position);
    }

    [Command]
    private void CmdReportCollision(Vector2 position)
    {
        // The server now tells all other clients to show the spark
        RpcSpawnSpark(position);
    }

    [ClientRpc(includeOwner = false)]
    private void RpcSpawnSpark(Vector2 position) => ShowSpark(position);

    private void ShowSpark(Vector2 position)
    {
        if (_sparkPool == null) return;

        GameObject spark = _sparkPool.GetObject(position, Quaternion.identity);
        spark.GetComponent<ParticleSystem>().Play();
        StartCoroutine(ReturnToPoolAfterDelay(spark, 1f));
    }

    private IEnumerator ReturnToPoolAfterDelay(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        _sparkPool.ReturnObject(obj);
    }
}
