using System.Collections;
using System.Collections.Generic;
using UnityEngine;
 
public class GameManager : MonoBehaviour
{
    public GameObject[] objectsToCheck;
 
    public Animator animator;
 
    bool animationPlayed = false;
 
    public string animationTriggerName = "animate";
    public float moveSpeed = 0.1f;
 
 
    [SerializeField]
    Curseur curseur;
 
 
    protected virtual void FixedUpdate()
    {
        if (Input.GetKey(KeyCode.RightArrow)) curseur.MoveX(1 * moveSpeed);
        if (Input.GetKey(KeyCode.LeftArrow)) curseur.MoveX(-1 * moveSpeed);
        if (Input.GetKey(KeyCode.UpArrow)) curseur.MoveY(1 * moveSpeed);
        if (Input.GetKey(KeyCode.DownArrow)) curseur.MoveY(-1 * moveSpeed);
        if ( Input.GetKey(KeyCode.Space)) curseur.Trigger();
    }
 
 
    // Start is called before the first frame update
    void Start()
    {
 
    }
 
    // Update is called once per frame
    void Update()
    {
 
        bool allEnabled = true;
 
        foreach (GameObject obj in objectsToCheck)
        {
            if (obj == null || !obj.activeInHierarchy)
            {
                allEnabled = false;
 
                break;
 
            }
        }
 
        if (allEnabled && !animationPlayed)
        {
            Debug.Log("Got to animate!");
            if (animator != null)
            {
                animator.SetTrigger(animationTriggerName);
                Debug.Log("Animating!");
                animationPlayed = true;
            }
            else
            {
                Debug.LogError("l'animation n'est pas assignée");
            }
        }
 
    }
 
 
 
 
 
}