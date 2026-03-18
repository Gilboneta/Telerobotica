#!/usr/bin/env python3
import rclpy
from rclpy.node import Node
from rclpy.qos import qos_profile_sensor_data
from sensor_msgs.msg import CompressedImage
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
        self.activo = False       # activa el movimiento del robot
        self.x_objetivo = None    # posición x del botón detectado

        # --- Suscripciones ---
        self.create_subscription(
            CompressedImage,
            '/image_raw/compressed',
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

        # --- Timer para control del robot ---
        self.create_timer(0.1, self.controlar_robot)

        self.get_logger().info("Nodo YOLO listo, esperando órdenes de Unity...")

    # --- Guardar cada frame ---
    def guardar_video(self, msg):
        self.imagen_actual = self.bridge.compressed_imgmsg_to_cv2(msg, desired_encoding='bgr8')
        
        # Solo log de resolución una vez
        if not self._check_res:
            alto, ancho, _ = self.imagen_actual.shape
            self.get_logger().info(f"RESOLUCIÓN DETECTADA: {ancho}x{alto}")
            self._check_res = True

        # --- Detección continua si activo ---
        if self.activo and self.imagen_actual is not None:
            resultados = self.modelo(self.imagen_actual)
            if len(resultados[0].boxes) > 0:
                caja = resultados[0].boxes[0]
                x, _, w, _ = caja.xywhn[0].tolist()  # Solo nos importa x y ancho
                self.x_objetivo = x

                # Publicar coordenadas a Unity (aunque Unity solo use x si quieres)
                mensaje = Float32MultiArray()
                mensaje.data = [x, w]
                self.publicador.publish(mensaje)

                # Diagnóstico opcional: guardar imagen
                cv2.imwrite('lo_que_ve_la_ia.jpg', self.imagen_actual)

    # --- Callback de Unity ---
    def procesar_orden(self, msg):
        self.get_logger().info("Orden recibida de Unity: comenzar detección y centrado")
        self.activo = True

    # --- Control lateral del robot ---
    def controlar_robot(self):
        if not self.activo or self.x_objetivo is None:
            return

        error = self.x_objetivo - 0.5  # distancia del centro horizontal
        twist = Twist()
        dead_zone = 0.05       # tolerancia para no oscilar
        velocidad_fija = 0.05  # velocidad lateral fija

        if abs(error) > dead_zone:
            # Mover lateralmente a velocidad fija según dirección
            twist.linear.y = velocidad_fija if error > 0 else -velocidad_fija
        else:
            twist.linear.y = 0.0
            self.get_logger().info("Botón centrado horizontalmente!")
            self.activo = False  # opcional: parar detección al centrar

        # No mover hacia adelante ni en vertical
        twist.linear.x = 0.0
        twist.linear.z = 0.0
        twist.angular.x = 0.0
        twist.angular.y = 0.0
        twist.angular.z = 0.0

        self.cmd_vel_pub.publish(twist)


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
