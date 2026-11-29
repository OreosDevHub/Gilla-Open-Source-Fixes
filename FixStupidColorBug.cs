using UnityEngine;

public class FixStupidColorBug : MonoBehaviour
{
    [Header("Drag in the PlayerAvatar_Mirror into main and add a ApeColorEmergency to a empty object and set it up for the Firstperson body")]
    [Header("this sets the color because the color stuff only sets apecolor")]
    public ApeColor main;
    public ApeColorEmergency emer;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
       emer.furColor  = main.furColor;
    }
}
