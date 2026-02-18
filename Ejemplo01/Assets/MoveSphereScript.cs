using System.Collections; //Siempre necesario
using System.Collections.Generic; //Siempre necesario
using UnityEngine; //Siempre necesario

public class MoveSphereScript : MonoBehaviour //Se crea una clase heredada de MonoBehaviour, permite que el script se use en un GameObject (vicular el script a un objeto)
{
    private Rigidbody sphereRigidBody; //Variable privada para almacenar el RigidBody de la esfera. Sin RigidBody no hay física
    // Start is called before the first frame update
    public float velocidad = 10f; //Variable pública que define la fuerza del movimiento. Al ser public aparece en el Inspector y se puede cambiar el valor sin tocar el código
    
    void Start() //Se ejecuta uan sola vez cuando empieza el juego, antes del primer frame
    {
        this.sphereRigidBody = GetComponent<Rigidbody>(); //Guarda el RigidBody de la esfera (porque el script está vinculado a la esfera) en la variable. 
    }

    // Update is called once per frame
    void FixedUpdate() //Se ejecuta en intervaos fijos, utilizado para física
    {
    
    	float moveX = 0f; //Variable para guardar el movimiento a Izquierda/Derecha
    	float moveZ = 0f; //Variable para guardar el movimiento a Adelante/Atrás
    	
        if (Input.GetKey(KeyCode.W)) //Si se presiona W
        {
            moveZ = 1f; //Movimiento hacia delante, eje Z positivo
        } 
        if (Input.GetKey(KeyCode.S)) //Si se presiona S
        {
             moveZ = -1f; //Movimiento hacia atrás, eje Z negativo
        } 
        if (Input.GetKey(KeyCode.D)) //Si se presiona D
        {
             moveX = 1f; //Movimiento hacia derecha, eje X positivo    
        }
        if (Input.GetKey(KeyCode.A)) //Si se presiona A
        {
             moveX = -1f; //Movimiento hacia izquierda, eje X negativo     
        }
        
        Vector3 movimiento = new Vector3(moveX, 0, moveZ).normalized; //Vector de movimiento. X --> derecha/izquierda, Y = 0, Z --> adelante/atrás. 
        							      //Normalized sirve para que no se sumen las velocidades al ir en diagonal.
        
        sphereRigidBody.AddForce(movimiento * velocidad, ForceMode.Force); //Aplica fuerza física a la esfera. Multiplica la intensidad de la fuerza por la dirección del movimiento. 
        								   // ForceMode.Force indica como se aplica la fuerza, en este caso fuerza continua y suave
  
    }
}
