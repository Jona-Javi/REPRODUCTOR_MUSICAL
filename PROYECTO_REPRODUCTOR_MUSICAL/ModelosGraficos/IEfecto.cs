using System;
using System.Drawing;

namespace PROYECTO_REPRODUCTOR_MUSICAL.ModelosGraficos
{
    // Define el contrato abstracto fundamental para la implementación de objetos dinámicos.
    // Promueve el polimorfismo y el acoplamiento débil dentro del motor de renderizado gráfico.
    public interface IEfecto
    {
        //Actualiza el estado de las variables físicas y geométricas del objeto 
        // en función de la amplitud de onda (volumen)
        void Actualizar(int volumen);
        //Ejecuta el algoritmo de dibujo geométrico y renderizado vectorial 
      
        void Dibujar();
    }

    //Proveedor global de estado y contexto de renderizado 
    //Centraliza el acceso al pipeline gráfico y dimensiones del lienzo, eliminando la necesidad 
    // de inyección redundante de dependencias en los métodos de dibujo individuales.
 
    public static class GraphicsContext
    {
        //Obtiene o establece la referencia activa del lienzo del dispositivo gráfico
        public static Graphics Current { get; set; }


        //Obtiene o establece las dimensiones en píxeles (ancho y alto) del contenedor de dibujo actual.
        public static System.Drawing.Size CanvasSize { get; set; }
    }
}