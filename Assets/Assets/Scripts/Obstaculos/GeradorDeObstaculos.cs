using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Integrante 3: criação e geração aleatória de obstáculos.
///
/// - Cria carros e ônibus em faixas aleatórias, acima da tela, em intervalos aleatórios.
/// - Os obstáculos descem junto com a estrada (BackgroundController, Integrante 2).
/// - Ficam mais rápidos e mais frequentes conforme a VelocidadeProgressiva (Integrante 5).
/// - Nunca bloqueia todas as faixas de um lado da rodovia: sempre existe passagem.
/// - Na troca automática de pista (a cada marco de pontos), limpa a área onde o carro vai chegar.
/// - Ao reiniciar o jogo (GameManager, Integrante 4), remove todos os obstáculos.
///
/// Vai em um GameObject vazio chamado "GeradorDeObstaculos".
/// Arraste os sprites dos obstáculos para a lista "Sprites" e o EstradaBackground para "Estrada".
/// </summary>
public class GeradorDeObstaculos : MonoBehaviour
{
    [Header("Referências")]
    [Tooltip("Sprites dos obstáculos (obstaculo_carro1, obstaculo_carro2, obstaculo_onibus).")]
    [SerializeField] private Sprite[] sprites;

    [Tooltip("O EstradaBackground. Se ficar vazio, é procurado na cena automaticamente.")]
    [SerializeField] private BackgroundController estrada;

    [Header("Faixas (posição no desenho da estrada, de 0 a 1)")]
    [Tooltip("Centro de cada faixa do lado ESQUERDO, medido na imagem EstradaLoop (0 = borda esquerda, 1 = borda direita).")]
    [SerializeField] private float[] faixasEsquerda = { 0.193f, 0.261f, 0.325f, 0.392f };

    [Tooltip("Centro de cada faixa do lado DIREITO, medido na imagem EstradaLoop.")]
    [SerializeField] private float[] faixasDireita = { 0.607f, 0.674f, 0.737f, 0.805f };

    [Header("Geração")]
    [Tooltip("Intervalo mínimo e máximo (s) entre obstáculos, na velocidade inicial.")]
    [SerializeField] private Vector2 intervalo = new Vector2(0.7f, 1.4f);

    [Tooltip("Intervalo nunca fica menor que isso, mesmo em alta velocidade.")]
    [SerializeField] private float intervaloMinimo = 0.3f;

    [Tooltip("Chance (0 a 1) de o obstáculo surgir no mesmo lado em que o jogador está.")]
    [Range(0f, 1f)] [SerializeField] private float chanceLadoDoJogador = 0.75f;

    [Tooltip("Máximo de faixas ocupadas ao mesmo tempo, na mesma altura, em cada lado. Deixe menor que o número de faixas.")]
    [Min(1)] [SerializeField] private int maxFaixasOcupadas = 2;

    [Tooltip("Altura da \"linha\" usada para contar faixas ocupadas. Maior = mais espaço para desviar.")]
    [SerializeField] private float alturaDaLinha = 4.5f;

    [Tooltip("Espaço mínimo entre dois obstáculos na mesma faixa.")]
    [SerializeField] private float espacoNaFaixa = 1.5f;

    [Header("Movimento")]
    [Tooltip("Velocidade própria dos carros, em fração da velocidade da estrada. 0 = parados na pista; 0.5 = metade da velocidade do jogador.")]
    [Range(0f, 0.95f)] [SerializeField] private float velocidadePropria = 0.45f;

    [Header("Aparência")]
    [Tooltip("Largura dos obstáculos, em unidades (as faixas têm cerca de 1,2).")]
    [SerializeField] private float largura = 0.95f;

    [Tooltip("Tamanho do colisor em relação ao desenho. Menor que 1 deixa a batida mais justa.")]
    [Range(0.5f, 1f)] [SerializeField] private float tamanhoColisor = 0.85f;

    [SerializeField] private int ordemDeDesenho = 1;
    [SerializeField] private string tagObstaculo = "Obstaculo";

    // ----------------------------------------------------------------------------

    private readonly List<Obstaculo> ativos = new List<Obstaculo>();
    private Camera cam;
    private Transform jogador;
    private float velocidadeEstradaInicial;
    private float proximoEm;
    private Sprite spriteReserva;

    /// <summary>Velocidade atual com que os obstáculos descem na tela (unidades/s).</summary>
    public float VelocidadeDeQueda => VelocidadeDaEstradaNoMundo() * (1f - velocidadePropria);

    /// <summary>Abaixo deste Y o obstáculo é destruído.</summary>
    public float LimiteInferiorY => CentroCameraY() - MeiaAlturaCamera() - 1f;

    private float LimiteSuperiorY => CentroCameraY() + MeiaAlturaCamera() + 1f;

    public int QuantidadeAtiva => ativos.Count;

    // ------------------------------------------------------------------ Unity

    private void Awake()
    {
        cam = Camera.main;
        if (estrada == null)
            estrada = FindAnyObjectByType<BackgroundController>();
    }

    private void Start()
    {
        var player = GameObject.FindWithTag("Player");
        if (player != null) jogador = player.transform;

        if (estrada != null) velocidadeEstradaInicial = estrada.velocidade;
        else Debug.LogWarning("GeradorDeObstaculos: EstradaBackground não encontrado. Usando velocidade padrão.");

        if (sprites == null || sprites.Length == 0)
            Debug.LogWarning("GeradorDeObstaculos: nenhum sprite na lista. Usando retângulos vermelhos.");

        AgendarProximo();
    }

    private void OnEnable()
    {
        GameManager.OnJogoReiniciado += LimparTudo;
        Pontuacao.OnMarco += LiberarPistaDeChegada;
    }

    private void OnDisable()
    {
        GameManager.OnJogoReiniciado -= LimparTudo;
        Pontuacao.OnMarco -= LiberarPistaDeChegada;
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.JogoEncerrado) return;

        proximoEm -= Time.deltaTime;
        if (proximoEm > 0f) return;

        TentarCriar();
        AgendarProximo();
    }

    // -------------------------------------------------------------- Geração

    private void AgendarProximo()
    {
        float multiplicador = Mathf.Max(1f, Multiplicador());
        float sorteado = Random.Range(intervalo.x, intervalo.y) / multiplicador;
        proximoEm = Mathf.Max(intervaloMinimo, sorteado);
    }

    private void TentarCriar()
    {
        Sprite sprite = SortearSprite();
        float escala = largura / Mathf.Max(0.01f, sprite.bounds.size.x);
        float meiaAltura = sprite.bounds.extents.y * escala;
        float y = LimiteSuperiorY + meiaAltura;

        // Escolhe o lado: na maioria das vezes, o lado em que o jogador está.
        int ladoJogador = LadoDoJogador();
        int lado = Random.value < chanceLadoDoJogador ? ladoJogador : -ladoJogador;

        int faixa = SortearFaixaLivre(lado, y, meiaAltura);
        if (faixa < 0)
        {
            // Lado cheio: tenta o outro lado antes de desistir desta vez.
            lado = -lado;
            faixa = SortearFaixaLivre(lado, y, meiaAltura);
            if (faixa < 0) return;
        }

        Criar(sprite, escala, lado, faixa, y);
    }

    private int SortearFaixaLivre(int lado, float y, float meiaAltura)
    {
        float[] faixas = FaixasDoLado(lado);
        if (faixas == null || faixas.Length == 0) return -1;

        // Quais faixas já têm obstáculo perto do topo (na mesma "linha")?
        var ocupadas = new HashSet<int>();
        var bloqueadas = new HashSet<int>();

        foreach (var o in ativos)
        {
            if (o == null || o.Lado != lado) continue;

            float topo = o.transform.position.y + o.MeiaAltura;
            float baseNova = y - meiaAltura;

            if (topo > baseNova - alturaDaLinha)
                ocupadas.Add(o.Faixa);

            if (topo > baseNova - espacoNaFaixa)
                bloqueadas.Add(o.Faixa);
        }

        // Garante passagem: não ocupa mais faixas do que o permitido.
        int limite = Mathf.Min(maxFaixasOcupadas, faixas.Length - 1);
        bool linhaCheia = ocupadas.Count >= limite;

        var candidatas = new List<int>();
        for (int i = 0; i < faixas.Length; i++)
        {
            if (bloqueadas.Contains(i)) continue;
            // Com a linha cheia, só pode reforçar uma faixa que já está ocupada (fila na mesma faixa).
            if (linhaCheia && !ocupadas.Contains(i)) continue;
            candidatas.Add(i);
        }

        if (candidatas.Count == 0) return -1;
        return candidatas[Random.Range(0, candidatas.Count)];
    }

    private void Criar(Sprite sprite, float escala, int lado, int faixa, float y)
    {
        var go = new GameObject("Obstaculo_" + sprite.name);
        go.transform.SetParent(transform, true);
        go.transform.position = new Vector3(PosicaoXDaFaixa(lado, faixa), y, 0f);
        go.transform.localScale = Vector3.one * escala;
        go.tag = tagObstaculo;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = ordemDeDesenho;
        if (sprite == spriteReserva) sr.color = new Color(0.85f, 0.15f, 0.15f, 1f);

        // Dynamic + gravidade 0 + colisor normal: garante que o Trigger do carro do jogador
        // (Kinematic, Integrante 1) detecte a batida e chame o OnTriggerEnter2D do ColisaoJogador.
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = false;
        col.size = (Vector2)sprite.bounds.size * tamanhoColisor;
        col.offset = sprite.bounds.center;

        var obstaculo = go.AddComponent<Obstaculo>();
        obstaculo.Configurar(this, faixa, lado);
        ativos.Add(obstaculo);
    }

    private Sprite SortearSprite()
    {
        if (sprites != null && sprites.Length > 0)
        {
            Sprite s = sprites[Random.Range(0, sprites.Length)];
            if (s != null) return s;
        }

        if (spriteReserva == null)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            spriteReserva = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 0.5f);
            spriteReserva.name = "Reserva";
        }
        return spriteReserva;
    }

    // --------------------------------------------------- Integração com os outros

    /// <summary>Chamado pelo Obstaculo quando é destruído.</summary>
    public void Remover(Obstaculo o)
    {
        ativos.Remove(o);
    }

    /// <summary>Reinício do jogo: remove todos os obstáculos e recomeça a contagem.</summary>
    public void LimparTudo()
    {
        foreach (var o in ativos.ToArray())
            if (o != null) Destroy(o.gameObject);

        ativos.Clear();
        AgendarProximo();
    }

    // A cada marco de pontos, o TrocaDePista (Integrante 5) leva o carro para o outro lado.
    // Remove os obstáculos que estariam no caminho de chegada para a batida não ser injusta.
    private void LiberarPistaDeChegada(int marco)
    {
        if (jogador == null) return;

        int ladoDestino = -LadoDoJogador();
        float yJogador = jogador.position.y;

        foreach (var o in ativos.ToArray())
        {
            if (o == null || o.Lado != ladoDestino) continue;

            float y = o.transform.position.y;
            if (y > yJogador - 2.5f && y < yJogador + 8f)
                o.Sumir();
        }

        proximoEm = Mathf.Max(proximoEm, 1f);
    }

    // ------------------------------------------------------------- Auxiliares

    private int LadoDoJogador()
    {
        float centro = estrada != null ? estrada.transform.position.x : 0f;
        if (jogador == null) return -1;
        return jogador.position.x < centro ? -1 : 1;
    }

    private float[] FaixasDoLado(int lado) => lado < 0 ? faixasEsquerda : faixasDireita;

    /// <summary>Converte a posição da faixa no desenho (0 a 1) para X no mundo.</summary>
    public float PosicaoXDaFaixa(int lado, int faixa)
    {
        float u = FaixasDoLado(lado)[faixa];
        float centro = estrada != null ? estrada.transform.position.x : 0f;
        float larguraEstrada = estrada != null ? estrada.transform.lossyScale.x : 18f;
        return centro + (u - 0.5f) * larguraEstrada;
    }

    private float VelocidadeDaEstradaNoMundo()
    {
        if (estrada == null) return 8f;

        // O BackgroundController move a textura (offset/segundo). Em unidades do mundo:
        // offset * altura do quad / repetição da textura.
        float altura = estrada.transform.lossyScale.y;
        float repeticao = 1f;
        if (estrada.render != null && estrada.render.sharedMaterial != null)
            repeticao = Mathf.Max(0.01f, estrada.render.sharedMaterial.mainTextureScale.y);

        return Mathf.Abs(estrada.velocidade * estrada.vertical) * altura / repeticao;
    }

    private float Multiplicador()
    {
        if (VelocidadeProgressiva.Instance != null)
            return VelocidadeProgressiva.Instance.Multiplicador;
        if (estrada != null && velocidadeEstradaInicial > 0f)
            return estrada.velocidade / velocidadeEstradaInicial;
        return 1f;
    }

    private float CentroCameraY() => cam != null ? cam.transform.position.y : 0f;
    private float MeiaAlturaCamera() => cam != null && cam.orthographic ? cam.orthographicSize : 5f;

    // Mostra as faixas na aba Scene (linhas amarelas).
    private void OnDrawGizmosSelected()
    {
        if (estrada == null) estrada = FindAnyObjectByType<BackgroundController>();
        Gizmos.color = Color.yellow;
        for (int lado = -1; lado <= 1; lado += 2)
        {
            var faixas = FaixasDoLado(lado);
            if (faixas == null) continue;
            for (int i = 0; i < faixas.Length; i++)
            {
                float x = PosicaoXDaFaixa(lado, i);
                Gizmos.DrawLine(new Vector3(x, -6f, 0f), new Vector3(x, 6f, 0f));
            }
        }
    }
}
