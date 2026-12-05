using System;
using System.Collections.Generic;

namespace ShokuPan.Core
{
    [Serializable]
    public class StationPlacement
    {
        public StationType type;
        /// <summary>Puesto dentro del tipo. En el moldeado, el puesto N corresponde a la receta N.</summary>
        public int index;
        /// <summary>Cuerpo visible del mueble.</summary>
        public RectF body;
        /// <summary>Zona del piso en la que el panadero queda "frente" a la estación.</summary>
        public RectF zone;
    }

    /// <summary>
    /// Distribución de la panadería. En Unity se arma leyendo los StationView de la escena;
    /// CreateDefault es la distribución con la que se genera la escena y se corren las pruebas.
    /// </summary>
    [Serializable]
    public class KitchenLayout
    {
        public RectF walkArea;
        public Vec2 playerStart;
        public List<StationPlacement> stations = new List<StationPlacement>();
        public List<Vec2> queueSpots = new List<Vec2>();
        public Vec2 customerEntry;

        public int FindStation(StationType type, int index)
        {
            for (int i = 0; i < stations.Count; i++)
                if (stations[i].type == type && stations[i].index == index) return i;
            return -1;
        }

        public int FindStation(StationType type)
        {
            for (int i = 0; i < stations.Count; i++)
                if (stations[i].type == type) return i;
            return -1;
        }

        public int StationAt(Vec2 p)
        {
            for (int i = 0; i < stations.Count; i++)
                if (stations[i].zone.Contains(p)) return i;
            return -1;
        }

        public int CountStations(StationType type)
        {
            int n = 0;
            for (int i = 0; i < stations.Count; i++)
                if (stations[i].type == type) n++;
            return n;
        }

        /// <summary>
        /// Distribución base en la pantalla de 180 × 320 px: producción arriba y a los lados,
        /// vitrina y mostrador abajo, fila de clientes en el borde inferior.
        /// </summary>
        public static KitchenLayout CreateDefault()
        {
            return CreateDefault(4);
        }

        /// <param name="boards">Puestos de la mesa de moldeado: uno por familia de recetas.</param>
        public static KitchenLayout CreateDefault(int boards)
        {
            var k = new KitchenLayout();

            // Piso caminable (posición de los pies del panadero).
            k.walkArea = PixelSpace.Rect(38, 76, 104, 148);   // x 38..142, y 76..224
            k.playerStart = PixelSpace.Point(90, 150);

            // Pared de arriba: amasado, puesto de matcha (día 11) y un puesto de 16 px por familia.
            Add(k, StationType.Kneading, 0, PixelSpace.Rect(30, 46, 28, 28), PixelSpace.Rect(38, 76, 20, 20));
            Add(k, StationType.Kneading, 1, PixelSpace.Rect(58, 46, 18, 28), PixelSpace.Rect(58, 76, 18, 20));
            for (int i = 0; i < boards; i++)
            {
                float x = 76 + 16 * i;
                Add(k, StationType.Shaping, i, PixelSpace.Rect(x, 46, 16, 28), PixelSpace.Rect(x, 76, 16, 20));
            }

            // Pared izquierda: fermentadora, fregadero y teléfono.
            Add(k, StationType.Fermenter, 0, PixelSpace.Rect(6, 98, 24, 32), PixelSpace.Rect(38, 98, 20, 32));
            Add(k, StationType.Sink, 0, PixelSpace.Rect(6, 138, 24, 32), PixelSpace.Rect(38, 138, 20, 32));
            Add(k, StationType.Phone, 0, PixelSpace.Rect(6, 180, 24, 22), PixelSpace.Rect(38, 180, 20, 22));

            // Pared derecha: plancha (día 13) junto a la mesa de la Plancha, horno y basura.
            Add(k, StationType.Griddle, 0, PixelSpace.Rect(150, 96, 24, 26), PixelSpace.Rect(122, 98, 20, 24));
            Add(k, StationType.Oven, 0, PixelSpace.Rect(150, 128, 24, 32), PixelSpace.Rect(122, 128, 20, 32));
            Add(k, StationType.Trash, 0, PixelSpace.Rect(150, 168, 24, 22), PixelSpace.Rect(122, 168, 20, 22));

            // Abajo: vitrina y mostrador con la caja.
            Add(k, StationType.Vitrina, 0, PixelSpace.Rect(8, 226, 96, 18), PixelSpace.Rect(38, 204, 64, 20));
            Add(k, StationType.Counter, 0, PixelSpace.Rect(108, 226, 42, 18), PixelSpace.Rect(108, 204, 34, 20));

            // Fila frente a la caja (posición de los pies): el primero frente a la registradora y los
            // demás detrás, hacia la izquierda, con lugar para pedidos de 3. La vista ubica a cada
            // cliente por su orden de llegada, así que la fila avanza cuando alguien se va.
            k.queueSpots.Add(PixelSpace.Point(138, 314));
            k.queueSpots.Add(PixelSpace.Point(102, 314));
            k.queueSpots.Add(PixelSpace.Point(66, 314));
            k.queueSpots.Add(PixelSpace.Point(30, 314));
            k.customerEntry = PixelSpace.Point(90, 352);

            return k;
        }

        static void Add(KitchenLayout k, StationType type, int index, RectF body, RectF zone)
        {
            k.stations.Add(new StationPlacement { type = type, index = index, body = body, zone = zone });
        }
    }
}
