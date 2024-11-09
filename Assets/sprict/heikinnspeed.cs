using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class heikinnspeed : MonoBehaviour
{
    private Vector3 _prevPosition;
    // Start is called before the first frame update
    void Start()
    {
        _prevPosition = this.transform.position;
    }

    // Update is called once per frame
    void Update()
    {
        if (Mathf.Approximately(Time.deltaTime, 0))
            return;
        var position = transform.position;
        var velocity = (position - _prevPosition) / Time.deltaTime;
        print($"velocity = {velocity}");
        _prevPosition = position;
    }
}
