using UnityEngine;

namespace Iris.Gameplay
{
    /// <summary>
    /// Componente colocado en el GameObject hijo 'ZonaNearMiss' (Layer: NearMiss)
    /// para separar físicamente la detección de esquive cercano de la de colisión.
    /// </summary>
    public class DetectorNearMiss : MonoBehaviour
    {
        public Obstaculo3D obstaculoPadre;

        private void Awake()
        {
            if (obstaculoPadre == null)
                obstaculoPadre = GetComponentInParent<Obstaculo3D>();
        }
    }
}
