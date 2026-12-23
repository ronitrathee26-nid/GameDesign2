using System;
using UnityEngine;

//put this script on a bowling pin
//this script will change the color of the bowling pin when it is collided with
public class bowlingpin : MonoBehaviour
{
    private void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.CompareTag("Ball"))
        {
            //we want to change the color of the bowling pin 
            GetComponent<MeshRenderer>().material.color = Color.crimson;
            
            Debug.Log("changed color, before destroying");
            Destroy(gameObject,2f); //destroy the bowling pin
        }
    }


    private void OnDestroy()
    {
        Debug.Log("Do stuff before object is destroyed");
    }
}