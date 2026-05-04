#!/usr/bin/env python3
import rclpy
from rclpy.node import Node
from rclpy.qos import qos_profile_sensor_data
from sensor_msgs.msg import CompressedImage, JointState  # Importamos JointState para el taladro
from std_msgs.msg import String, Float32MultiArray
from geometry_msgs.msg import Twist
from cv_bridge import CvBridge
from ultralytics import YOLO
import cv2

class NodoYolo(Node):
    def __init__(self):
        super().__init__('nodo_yolo')
        
        # --- Modelo YOLO ---
        self.get_logger().info("Cargando modelo YOLO...")
        self.modelo = YOLO('best.pt')
        self.bridge = CvBridge()
        self.imagen_actual = None
        self._check_res = False
        
        # --- Variables de control ---
        self.activo = False       # Se activa al recibir la orden de Unity
        self.x_objetivo = None    # Coordenada X del botón (0.0 a 1.0)

        # --- Suscripciones ---
        self.create_subscription(
            CompressedImage,
            '/image_raw/compressed/principal',
            self.guardar_video,
            qos_profile_sensor_data
        )
        self.create_subscription(
            String,
            '/yolo/orden',
            self.procesar_orden,
            10
        )

        # --- Publicadores ---
        self.publicador = self.create_publisher(Float32MultiArray, '/yolo/coordenadas', 10)
        self.cmd_vel_pub = self.create_publisher(Twist, '/cmd_vel', 10)
        
        # Publicador para el taladro (usa el mismo tópico que tu script de Unity)
        self.joint_pub = self.create_publisher(JointState, '/joint_states', 10)

        # --- Timer para control del robot (10Hz) ---
        self.create_timer(0.1, self.controlar_robot)

        self.get_logger().info("Nodo YOLO listo. Esperando orden para centrar y subir taladro.")

    def guardar_video(self, msg):
        # Esta es tu lógica original de detección, no se ha tocado nada
        self.imagen_actual = self.bridge.compressed_imgmsg_to_cv2(msg, desired_encoding='bgr8')
        
        if not self._check_res:
            alto, ancho, _ = self.imagen_actual.shape
            self.get_logger().info(f"RESOLUCIÓN DETECTADA: {ancho}x{alto}")
            self._check_res = True

        if self.activo and self.imagen_actual is not None:
            resultados = self.modelo(self.imagen_actual)
            if len(resultados[0].boxes) > 0:
                caja = resultados[0].boxes[0]
                x, _, w, _ = caja.xywhn[0].tolist() 
                self.x_objetivo = x

                mensaje = Float32MultiArray()
                mensaje.data = [x, w]
                self.publicador.publish(mensaje)

    def procesar_orden(self, msg):
        self.get_logger().info("Orden recibida: Iniciando centrado...")
        self.activo = True

    def controlar_robot(self):
        # Si no hay detección activa o no vemos el botón, salimos
        if not self.activo or self.x_objetivo is None:
            return

        error = self.x_objetivo - 0.5
        twist = Twist()
        dead_zone = 0.05
        velocidad_fija = 0.05

        if abs(error) > dead_zone:
            # --- MIENTRAS NO ESTÉ CENTRADO: Mover el robot ---
            twist.linear.y = velocidad_fija if error > 0 else -velocidad_fija
            self.cmd_vel_pub.publish(twist)
        else:
            # --- CUANDO SE CENTRA: Acción final ---
            
            # 1. Detener el robot inmediatamente
            twist.linear.y = 0.0
            self.cmd_vel_pub.publish(twist)
            self.get_logger().info("¡Botón centrado horizontalmente!")

            # 2. Publicar el valor para subir el taladro (80935)
            self.enviar_comando_taladro(80935.0)
            self.get_logger().info("Enviando taladro a posición 80935.")

            # 3. Finalizar proceso: Paramos el nodo para que no haga nada más
            self.activo = False
            self.x_objetivo = None

    def enviar_comando_taladro(self, valor_posicion):
        """Crea y publica el mensaje JointState exactamente como lo espera Unity"""
        msg = JointState()
        msg.name = ["2J1"]
        # Respetamos el formato de tu script de Unity: [posición, 0.0]
        msg.position = [float(valor_posicion), 0.0]
        # Velocidad fija según tu código de C#
        msg.velocity = [200.0]
        
        self.joint_pub.publish(msg)

def main(args=None):
    rclpy.init(args=args)
    nodo = NodoYolo()
    try:
        rclpy.spin(nodo)
    except KeyboardInterrupt:
        pass
    finally:
        nodo.destroy_node()
        rclpy.shutdown()

if __name__ == '__main__':
    main()
