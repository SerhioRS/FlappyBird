using UnityEngine;

namespace Game.UI
{
    public sealed class Billboard : MonoBehaviour
    {
        public void LateUpdate()
        {
            transform.forward = Camera.main.transform.forward;
        } 
    }
}
