using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CaterpillarPrototype
{
    public sealed class CameraFollow : MonoBehaviour
    {
        public Transform target;
        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 desired = new Vector3(Mathf.Clamp(target.position.x, -5f, 5f), target.position.y - 2f, -20f);
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-5f * Time.deltaTime));
        }
    }
}
