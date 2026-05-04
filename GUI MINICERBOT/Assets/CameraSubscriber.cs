using UnityEngine;
using UnityEngine.UI;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Sensor;
using TMPro;

public class CameraSubscriber : MonoBehaviour
{
    [Header("Referencias de UI")]
    public RawImage displayGrande;   // El de 320x240
    public RawImage displayPequeño; // El de 80x60
    public TMP_Dropdown selector;   // Tu menú desplegable

    [Header("Configuración de Tópicos")]
    public string topicSimulador = "/simulated_camera/image_raw/compressed";
    public string topicRealPrincipal = "/image_raw/compressed/principal";
    public string topicRealSecundario = "/image_raw/compressed_2";

    private ROSConnection ros;
    private string topicActualVariable;
    
    // Almacenamiento de texturas
    private Texture2D tex1; // La que cambia (Sim o Real 1)
    private Texture2D tex2; // La fija (Real 2)
    
    private bool esModoReal = true;
    private bool estaIntercambiado = false;

    void Start()
    {
        ros = ROSConnection.GetOrCreateInstance();
        
        // Configurar el Dropdown
        selector.onValueChanged.AddListener(delegate { ActualizarSuscripciones(); });
        
        // Suscripción fija a la segunda cámara (siempre activa en el fondo)
        ros.Subscribe<CompressedImageMsg>(topicRealSecundario, Callback_Camara2);
        
        ActualizarSuscripciones();
    }

    void ActualizarSuscripciones()
    {
        // Cancelar suscripción anterior si existe
        if (!string.IsNullOrEmpty(topicActualVariable))
            ros.Unsubscribe(topicActualVariable);

        // 1. Detectar modo según el Dropdown (0 = Real, 1 = Simulado)
        esModoReal = (selector.value == 0);
        estaIntercambiado = false; // Resetear el swap al cambiar de modo

        // 2. Mostrar u ocultar la miniatura
        displayPequeño.gameObject.SetActive(esModoReal);

        // 3. Elegir nuevo tópico principal
        topicActualVariable = esModoReal ? topicRealPrincipal : topicSimulador;
        ros.Subscribe<CompressedImageMsg>(topicActualVariable, Callback_Camara1);
    }

    // Callback para la cámara que depende del Dropdown
    void Callback_Camara1(CompressedImageMsg message)
    {
        if (tex1 == null) tex1 = new Texture2D(2, 2);
        tex1.LoadImage(message.data);
        RefrescarPantallas();
    }

    // Callback para la segunda cámara real (fija)
    void Callback_Camara2(CompressedImageMsg message)
    {
        if (tex2 == null) tex2 = new Texture2D(2, 2);
        tex2.LoadImage(message.data);
        RefrescarPantallas();
    }

    void RefrescarPantallas()
    {
        // Si estamos en simulación, solo dibujamos la principal en el grande
        if (!esModoReal)
        {
            if (tex1) displayGrande.texture = tex1;
            return;
        }

        // Si estamos en modo Real, aplicamos la lógica de intercambio
        if (!estaIntercambiado)
        {
            if (tex1) displayGrande.texture = tex1;
            if (tex2) displayPequeño.texture = tex2;
        }
        else
        {
            if (tex2) displayGrande.texture = tex2;
            if (tex1) displayPequeño.texture = tex1;
        }
    }

    // FUNCIÓN PARA EL BOTÓN (RawImage pequeño)
    public void ClickEnMiniatura()
    {
        if (esModoReal)
        {
            estaIntercambiado = !estaIntercambiado;
            Debug.Log("Intercambio de cámaras: " + estaIntercambiado);
        }
    }
}
