using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class IntroController : MonoBehaviour
{
   
    [SerializeField]
    [TextArea(5,6)]
    private List<string> listIntros = new List<string>();
    [SerializeField]
    [TextArea(3,4)]
    private string[] introCaso1,introCaso4;
    [SerializeField]
    private TextMeshProUGUI txtIntroduccion;
    [SerializeField]
    private GameObject panelIntroduccion;
    [SerializeField]
    private ApiManager api; // Referencia al ApiManager
    [SerializeField]
    private DialogosManager dialogosManager; // Referencia al DialogoManager
    [SerializeField]
    private GameObject btnAceptar;
    [SerializeField]
    private GameObject panelAnimaciones,camaraAnima;
    [SerializeField]
    private PresentarInfoSalas infoSala;
    [SerializeField]
    private AudioClip audioBienvenidaGeneral,audioIntroC1,audioIntroC2;
    [SerializeField]
    private AudioSource audioSource;

    void Start()
    {
        Debug.Log("Vamos a inicializar el intro controller");
         btnAceptar.SetActive(false);
        if (api != null)
        {
         Debug.Log("Obtenermos el NumeroAleatorioGeneradoEvent.");
            OnNumeroAleatorioGenerado(api.getNroCaso());
        }
        else
        {
            Debug.LogError("ApiManager no asignado en el Inspector.");
        }
    }

 

    private void OnNumeroAleatorioGenerado(int numeroAleatorio)
    {
        panelIntroduccion.SetActive(true);
        Debug.Log("N�mero aleatorio recibido en IntroController: " + numeroAleatorio);

        // E2 (#66): los textos salen del paquete; introCaso1/introCaso4 quedan de respaldo
        audioSource.clip = audioBienvenidaGeneral;
        audioSource.Play();
        StartCoroutine(escribirIntro(Texto(CasoEnJuego.Paquete.comun.introGeneral, 0)));
      
        btnAceptar.GetComponent<Button>().onClick.RemoveAllListeners();
        btnAceptar.GetComponent<Button>().onClick.AddListener(() =>
        {
            cambiarDialgo(numeroAleatorio);


        });
    }

    private string Texto(string delPaquete, int indice)
    {
        if (!string.IsNullOrEmpty(delPaquete)) return delPaquete;
        string[] respaldo = CasoEnJuego.UsaEscenaCaso4 ? introCaso4 : introCaso1;
        return respaldo != null && indice < respaldo.Length ? respaldo[indice] : "";
    }

    IEnumerator escribirIntro(string texto)
    {
        yield return TextoEscrito.Escribir(txtIntroduccion, texto, TextoEscrito.RAPIDO);
        btnAceptar.SetActive(true);
      
    }

    public void cambiarDialgo(int numeroAleatorio)
    {
        btnAceptar.gameObject.SetActive(false);
        // El audio grabado narra la intro de los casos 1 y 4: un caso nuevo muestra su texto sin audio.
        AudioClip audioCaso = CasoEnJuego.Id == 1 ? audioIntroC1 : CasoEnJuego.Id == 4 ? audioIntroC2 : null;
        if (audioCaso != null)
        {
            audioSource.clip = audioCaso;
            audioSource.Play();
        }
        StartCoroutine(escribirIntro(Texto(CasoEnJuego.Paquete.textos.introCaso, 1)));
        btnAceptar.GetComponent<Button>().onClick.RemoveAllListeners();
        btnAceptar.GetComponent<Button>().onClick.AddListener(() =>
        {
          //  dialogosManager.darFuncionBtnAceptar();
            panelIntroduccion.SetActive(false);
            StartCoroutine(infoSala.ejecutarAnimacion());

        });
    }
}
