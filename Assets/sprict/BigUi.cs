using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class BigUi : MonoBehaviour
{
    [SerializeField] GameObject rect;
    private Transform Trect;

    public float scale = 1.2f;

    Vector3 originalScale;

    void Start()
    {
        Trect = rect.GetComponent<Transform>();
        originalScale = Trect.localScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        print("のってます");
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Trect.localScale = originalScale;
    }
}
