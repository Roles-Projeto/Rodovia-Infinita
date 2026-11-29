using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Integrante 6: tela inicial do jogo, criada por código (mesmo estilo da tela de Game Over).
/// Basta adicionar este script no GameObject "GameManager".
///
/// - Ao abrir o jogo, tudo fica congelado (timeScale = 0) e o carro sem controle.
/// - O botão "JOGAR" (ou Enter / Espaço) começa a partida usando GameManager.ReiniciarJogo(),
///   que já zera pontuação, velocidade e posição do carro.
/// - Mostra o recorde salvo pelo script de Pontuação (Integrante 5).
/// </summary>
public class TelaInicialUI : MonoBehaviour
{
    [Header("Textos")]
    [SerializeField] private string titulo = "RODOVIA INFINITA";
    [SerializeField] private string instrucoes = "← / → ou A / D para trocar de faixa\nDesvie dos obstáculos!";
    [SerializeField] private string textoBotao = "JOGAR";

    private GameObject canvasRaiz;
    private Text txtRecorde;
    private Text txtPiscando;
    private Font fonte;
    private bool aberta;

    public static bool PartidaIniciada { get; private set; }

    private void Awake()
    {
        PartidaIniciada = false;
        fonte = Font.CreateDynamicFontFromOSFont(new[] { "Impact", "Arial Black", "Arial" }, 64);
        Construir();
    }

    private IEnumerator Start()
    {
        // O botão precisa de um EventSystem na cena. Cria um só se não existir.
        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            var modulo = es.AddComponent<InputSystemUIInputModule>();
            modulo.AssignDefaultActions();
        }

        Abrir();

        // Espera 1 frame: o carro ativa o próprio controle no Start dele,
        // então desligamos de novo depois disso para garantir.
        yield return null;
        DesligarCarro();
    }

    private void Update()
    {
        if (!aberta) return;

        // Texto "PRESSIONE ENTER" piscando (tempo não escalado, pois o jogo está congelado).
        if (txtPiscando != null)
            txtPiscando.enabled = Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f;

        var k = Keyboard.current;
        if (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
            Jogar();
    }

    // ---------------------------------------------------------------- Fluxo

    private void Abrir()
    {
        aberta = true;
        Time.timeScale = 0f;
        DesligarCarro();
        AtualizarRecorde();
        canvasRaiz.SetActive(true);
    }

    private void Jogar()
    {
        if (!aberta) return;
        aberta = false;
        PartidaIniciada = true;
        canvasRaiz.SetActive(false);

        if (GameManager.Instance != null)
            GameManager.Instance.ReiniciarJogo(); // zera tudo, liga o carro e timeScale = 1
        else
            Time.timeScale = 1f;
    }

    private void DesligarCarro()
    {
        var carro = FindFirstObjectByType<PlayerCarController>();
        if (carro != null)
            carro.SetControleAtivo(false);
    }

    private void AtualizarRecorde()
    {
        if (txtRecorde == null) return;
        int recorde = Pontuacao.Instance != null ? Pontuacao.Instance.Recorde : 0;
        txtRecorde.text = "RECORDE  " + recorde.ToString("D6");
    }

    // ------------------------------------------------------------ Construção da UI

    private void Construir()
    {
        canvasRaiz = new GameObject("TelaInicialCanvas");
        canvasRaiz.transform.SetParent(transform, false);

        var canvas = canvasRaiz.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150; // acima do HUD (50) e do Game Over (100)

        var scaler = canvasRaiz.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasRaiz.AddComponent<GraphicRaycaster>();

        // Fundo escuro azulado (deixa ver a estrada atrás)
        Image fundo = CriarImagem("Fundo", canvasRaiz.transform, new Color(0.02f, 0.03f, 0.08f, 0.85f));
        Definir(fundo.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        Color amarelo = new Color(1f, 0.85f, 0.2f, 1f);

        // Título
        Text txtTitulo = CriarTexto("Titulo", fundo.transform, titulo, 150, amarelo);
        Definir(txtTitulo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(1800f, 200f));
        var contorno = txtTitulo.gameObject.AddComponent<Outline>();
        contorno.effectColor = Color.black;
        contorno.effectDistance = new Vector2(5f, -5f);
        var sombra = txtTitulo.gameObject.AddComponent<Shadow>();
        sombra.effectColor = new Color(1f, 0.5f, 0f, 0.5f);
        sombra.effectDistance = new Vector2(0f, -12f);

        // Faixa amarela embaixo do título (lembra a pintura da estrada)
        Image faixa = CriarImagem("Faixa", fundo.transform, amarelo);
        faixa.raycastTarget = false;
        Definir(faixa.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(900f, 8f));

        // Instruções
        Text txtInstr = CriarTexto("Instrucoes", fundo.transform, instrucoes, 42, new Color(0.9f, 0.9f, 0.9f, 1f));
        Definir(txtInstr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1400f, 140f));

        // Recorde
        txtRecorde = CriarTexto("Recorde", fundo.transform, "RECORDE  000000", 40, amarelo);
        Definir(txtRecorde.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(1000f, 60f));

        // Botão JOGAR
        Image imgBotao = CriarImagem("BotaoJogar", fundo.transform, Color.white);
        Definir(imgBotao.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -200f), new Vector2(480f, 110f));
        var botao = imgBotao.gameObject.AddComponent<Button>();
        botao.targetGraphic = imgBotao;
        var cores = botao.colors;
        cores.normalColor = new Color(0.1f, 0.6f, 0.2f, 1f);
        cores.highlightedColor = new Color(0.2f, 0.8f, 0.3f, 1f);
        cores.pressedColor = new Color(0.05f, 0.4f, 0.1f, 1f);
        cores.selectedColor = new Color(0.1f, 0.6f, 0.2f, 1f);
        cores.fadeDuration = 0.1f;
        botao.colors = cores;
        botao.onClick.AddListener(Jogar);

        Text txtBotao = CriarTexto("TextoBotao", imgBotao.transform, textoBotao, 56, Color.white);
        Definir(txtBotao.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // "Pressione ENTER" piscando
        txtPiscando = CriarTexto("Pressione", fundo.transform, "PRESSIONE ENTER OU ESPAÇO", 34, new Color(1f, 1f, 1f, 0.8f));
        Definir(txtPiscando.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -320f), new Vector2(1000f, 50f));

        // Créditos
        Text txtCreditos = CriarTexto("Creditos", fundo.transform, "PROJETO 03 — ADS", 26, new Color(1f, 1f, 1f, 0.5f));
        Definir(txtCreditos.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1000f, 40f));
    }

    private Image CriarImagem(string nome, Transform pai, Color cor)
    {
        var go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        var img = go.AddComponent<Image>();
        img.color = cor;
        return img;
    }

    private Text CriarTexto(string nome, Transform pai, string conteudo, int tamanho, Color cor)
    {
        var go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        var t = go.AddComponent<Text>();
        t.font = fonte;
        t.text = conteudo;
        t.fontSize = tamanho;
        t.color = cor;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    private void Definir(RectTransform rt, Vector2 ancoraMin, Vector2 ancoraMax, Vector2 posicao, Vector2 tamanho)
    {
        rt.anchorMin = ancoraMin;
        rt.anchorMax = ancoraMax;
        rt.anchoredPosition = posicao;
        rt.sizeDelta = tamanho;
    }
}
