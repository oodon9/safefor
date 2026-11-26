using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CrosswalkWalker : MonoBehaviour
{
    public WalkNode currentNode;
    public float moveSpeed = 1.8f;
    public float turnSpeed = 8.0f;
    public float reachDistance = 0.2f;
    [Tooltip("플레이 직후 출발까지 기다리는 시간(초) - 보행자마다 다르게 주면 자연스러움")]
    public float startDelay = 0f;

    private WalkNode previousNode;
    private WalkNode targetNode;
    private bool canMove = false;

    void Start()
    {
        if (currentNode != null)
        {
            // 세워 둔 위치에서 먼저 currentNode로 걸어가게 설정
            targetNode = currentNode;
        }

        StartCoroutine(StartMovingAfterDelay());
    }

    IEnumerator StartMovingAfterDelay()
    {
        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);

        canMove = true;
    }

    void Update()
    {
        if (!canMove || targetNode == null) return;

        Vector3 direction = targetNode.transform.position - transform.position;
        direction.y = 0f;

        if (direction.magnitude <= reachDistance)
        {
            previousNode = currentNode;
            currentNode = targetNode;
            PickNextNode();
            return;
        }

        if (direction.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }

        transform.position += direction.normalized * moveSpeed * Time.deltaTime;
    }

    void PickNextNode()
    {
        if (currentNode == null || currentNode.neighbors == null || currentNode.neighbors.Length == 0)
            return;

        List<WalkNode> candidates = new List<WalkNode>();
        foreach (WalkNode node in currentNode.neighbors)
        {
            if (node != null && node != previousNode)
                candidates.Add(node);
        }

        if (candidates.Count == 0 && previousNode != null)
            targetNode = previousNode;
        else if (candidates.Count > 0)
            targetNode = candidates[Random.Range(0, candidates.Count)];
    }
}