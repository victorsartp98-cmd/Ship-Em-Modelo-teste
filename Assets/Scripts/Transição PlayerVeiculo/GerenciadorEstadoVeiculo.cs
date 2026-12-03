using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class GerenciadorEstadoVeiculo : MonoBehaviour
{
    [System.Serializable]
    public class ConfiguracaoVeiculo
    {
        public string nomeVeiculo = "Veiculo";
        [Tooltip("Componente de controle do veículo (TruckController, CarController ou MotoController)")]
        public MonoBehaviour controllerScript;
        [Tooltip("Ponto de verificação de proximidade (ex: porta ou centro do veículo)")]
        public Transform pontoEntrada;
        [Tooltip("Onde o jogador aparece ao desembarcar")]
        public Transform pontoSaida;
        public float distanciaMaximaEntrar = 3.0f;
    }

    [Header("Referências do Jogador")]
    public GameObject playerObject;
    public Transform cameraPivotPlayer;
    public MonoBehaviour[] scriptsCameraPlayer;

    [Header("Veículos Disponíveis na Cena")]
    public List<ConfiguracaoVeiculo> veiculos = new List<ConfiguracaoVeiculo>();

    [Header("Câmera e Organização")]
    public Camera mainCamera;
    public SmoothCameraFollow smoothCameraFollow;
    public OrganizadorMouse3D organizadorMouse;

    [Header("Teclas")]
    public Key teclaEntrarSairVeiculo = Key.E;

    public bool EstaDirigindo => veiculoAtual != null;
    private ConfiguracaoVeiculo veiculoAtual = null;

    private Vector3 posLocalCameraNoPlayer;
    private Quaternion rotLocalCameraNoPlayer;

    private void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera != null && cameraPivotPlayer != null)
        {
            posLocalCameraNoPlayer = mainCamera.transform.localPosition;
            rotLocalCameraNoPlayer = mainCamera.transform.localRotation;
        }

        // Trava todos os veículos no início para nenhum andar sozinho
        foreach (var v in veiculos)
        {
            AlternarControleVeiculo(v, false);
        }

        AplicarEstadoAPe(false);
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        // Bloqueia entrada/saída enquanto estiver organizando caixas no modo TAB
        if (organizadorMouse != null && Cursor.lockState == CursorLockMode.None)
            return;

        if (Keyboard.current[teclaEntrarSairVeiculo].wasPressedThisFrame)
        {
            if (EstaDirigindo)
            {
                SairDoVeiculo();
            }
            else
            {
                TentarEntrarNoVeiculoMaisProximo();
            }
        }
    }

    private void TentarEntrarNoVeiculoMaisProximo()
    {
        if (playerObject == null) return;

        ConfiguracaoVeiculo maisProximo = null;
        float menorDistancia = float.MaxValue;

        foreach (var v in veiculos)
        {
            if (v.controllerScript == null) continue;

            Transform refEntrada = v.pontoEntrada != null ? v.pontoEntrada : v.controllerScript.transform;
            float dist = Vector3.Distance(playerObject.transform.position, refEntrada.position);

            if (dist <= v.distanciaMaximaEntrar && dist < menorDistancia)
            {
                menorDistancia = dist;
                maisProximo = v;
            }
        }

        if (maisProximo != null)
        {
            EntrarNoVeiculo(maisProximo);
        }
    }

    public void EntrarNoVeiculo(ConfiguracaoVeiculo veiculo)
    {
        veiculoAtual = veiculo;

        // 1. Desativa o jogador a pé
        if (scriptsCameraPlayer != null)
        {
            foreach (var script in scriptsCameraPlayer)
                if (script != null) script.enabled = false;
        }
        playerObject.SetActive(false);

        // 2. Configura a Main Camera para seguir o veículo selecionado
        if (mainCamera != null)
            mainCamera.transform.SetParent(null);

        if (smoothCameraFollow != null)
        {
            smoothCameraFollow.target = veiculo.controllerScript.transform;
            smoothCameraFollow.enabled = true;
        }

        // 3. Ativa apenas o veículo escolhido
        AlternarControleVeiculo(veiculo, true);
        AtualizarScriptsPausadosNoOrganizador();

        Debug.Log($"Entrou no veículo: {veiculo.nomeVeiculo}");
    }

    public void SairDoVeiculo()
    {
        if (veiculoAtual == null) return;

        ConfiguracaoVeiculo veiculoQueSaiu = veiculoAtual;
        AlternarControleVeiculo(veiculoQueSaiu, false);
        veiculoAtual = null;

        AplicarEstadoAPe(true, veiculoQueSaiu);
        Debug.Log($"Saiu do veículo: {veiculoQueSaiu.nomeVeiculo}");
    }

    private void AplicarEstadoAPe(bool reposicionarNaPorta, ConfiguracaoVeiculo ultimoVeiculo = null)
    {
        if (smoothCameraFollow != null)
            smoothCameraFollow.enabled = false;

        if (playerObject != null)
        {
            if (reposicionarNaPorta && ultimoVeiculo != null && ultimoVeiculo.controllerScript != null)
            {
                Transform tVeiculo = ultimoVeiculo.controllerScript.transform;
                Vector3 destinoSaida = ultimoVeiculo.pontoSaida != null
                    ? ultimoVeiculo.pontoSaida.position
                    : tVeiculo.position - tVeiculo.right * 2.0f;

                CharacterController cc = playerObject.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;

                playerObject.transform.position = destinoSaida;

                if (cc != null) cc.enabled = true;
            }

            playerObject.SetActive(true);
        }

        if (mainCamera != null && cameraPivotPlayer != null)
        {
            mainCamera.transform.SetParent(cameraPivotPlayer);
            mainCamera.transform.localPosition = posLocalCameraNoPlayer;
            mainCamera.transform.localRotation = rotLocalCameraNoPlayer;
        }

        if (scriptsCameraPlayer != null)
        {
            foreach (var script in scriptsCameraPlayer)
                if (script != null) script.enabled = true;
        }

        AtualizarScriptsPausadosNoOrganizador();
    }

    private void AlternarControleVeiculo(ConfiguracaoVeiculo v, bool ativo)
    {
        if (v == null || v.controllerScript == null) return;

        if (v.controllerScript is TruckController truck)
            truck.DefinirControleAtivo(ativo);
        else if (v.controllerScript is CarController car)
            car.DefinirControleAtivo(ativo);
        else if (v.controllerScript is MotoController moto)
            moto.DefinirControleAtivo(ativo);
        else
            v.controllerScript.enabled = ativo;
    }

    private void AtualizarScriptsPausadosNoOrganizador()
    {
        if (organizadorMouse == null) return;

        var lista = new List<MonoBehaviour>();

        if (EstaDirigindo)
        {
            if (veiculoAtual.controllerScript != null) lista.Add(veiculoAtual.controllerScript);
            if (smoothCameraFollow != null) lista.Add(smoothCameraFollow);
        }
        else
        {
            if (scriptsCameraPlayer != null)
                lista.AddRange(scriptsCameraPlayer);
        }

        organizadorMouse.scriptsParaPausar = lista.ToArray();
    }
}