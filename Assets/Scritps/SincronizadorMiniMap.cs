using UnityEngine;

public class SincronizadorMiniMap : MonoBehaviour
{
    [System.Serializable]
    public struct ParPonto
    {
        public Transform pontoMundo3D; // Arraste Ponto_1, Ponto_2...
        public RectTransform pontoMapaUI; // Arraste PosMapa_1, PosMapa_2...
    }

    public Camera cameraMiniMap;
    public RectTransform rectMiniMap;
    public ParPonto[] pontos;

    void LateUpdate()
    {
        if (cameraMiniMap == null || rectMiniMap == null) return;

        foreach (var par in pontos)
        {
            if (par.pontoMundo3D == null || par.pontoMapaUI == null) continue;

            // Converte a posição 3D do mundo para coordenadas de visão da câmara do minimapa (0 a 1)
            Vector3 viewportPos = cameraMiniMap.WorldToViewportPoint(par.pontoMundo3D.position);

            // Converte de (0 a 1) para as coordenadas locais do RectTransform do MiniMap
            float posX = (viewportPos.x - 0.5f) * rectMiniMap.rect.width;
            float posY = (viewportPos.y - 0.5f) * rectMiniMap.rect.height;

            par.pontoMapaUI.anchoredPosition = new Vector2(posX, posY);
        }
    }
}