using System.Collections;
using UnityEngine;

/// <summary>
/// Integrante 3: um obstáculo na rodovia (carro ou ônibus).
/// É criado pelo GeradorDeObstaculos. Desce pela tela junto com a estrada e se destrói
/// sozinho quando sai por baixo. Tem a tag "Obstaculo", usada pelo ColisaoJogador (Integrante 4).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class Obstaculo : MonoBehaviour
{
    private GeradorDeObstaculos gerador;
    private Rigidbody2D rb;
    private SpriteRenderer sprite;
    private BoxCollider2D colisor;
    private bool sumindo;

    /// <summary>Índice da faixa (0..N-1) e lado da rodovia (-1 = esquerda, 1 = direita).</summary>
    public int Faixa { get; private set; }
    public int Lado { get; private set; }

    /// <summary>Metade da altura do obstáculo, em unidades do mundo.</summary>
    public float MeiaAltura => sprite != null ? sprite.bounds.extents.y : 0.5f;

    public void Configurar(GeradorDeObstaculos dono, int faixa, int lado)
    {
        gerador = dono;
        Faixa = faixa;
        Lado = lado;

        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        colisor = GetComponent<BoxCollider2D>();
    }

    private void FixedUpdate()
    {
        if (gerador == null || rb == null) return;

        // Desce na velocidade definida pelo gerador (acompanha a velocidade da estrada).
        rb.linearVelocity = Vector2.down * gerador.VelocidadeDeQueda;

        if (transform.position.y < gerador.LimiteInferiorY - MeiaAltura)
            Destroy(gameObject);
    }

    /// <summary>Some com um fade rápido, sem poder causar batida (usado na troca de pista).</summary>
    public void Sumir()
    {
        if (sumindo) return;
        sumindo = true;
        if (colisor != null) colisor.enabled = false;
        StartCoroutine(Desaparecer());
    }

    private IEnumerator Desaparecer()
    {
        const float duracao = 0.25f;
        float t = 0f;
        Color cor = sprite.color;

        while (t < duracao)
        {
            t += Time.deltaTime;
            cor.a = 1f - Mathf.Clamp01(t / duracao);
            sprite.color = cor;
            yield return null;
        }

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (gerador != null) gerador.Remover(this);
    }
}
