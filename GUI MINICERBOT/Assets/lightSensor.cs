using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Std;

public class lightSensor : MonoBehaviour
{

    private ROSConnection ros;
    public Image ringImage; 
    public float maxValue = 50f; 
    
    // Start is called before the first frame update
    void Start()
    {
        ros = ROSConnection.GetOrCreateInstance();
        ros.Subscribe<Float32Msg>("/light_sensor", topic_callback); 
    }

    // Update is called once per frame
    void topic_callback(Float32Msg msg)
    {
        float normalizedValue = Mathf.Clamp01(msg.data / maxValue);
        
        // Actualizamos la UI en el hilo principal
        ringImage.fillAmount = normalizedValue;    
    }
}

