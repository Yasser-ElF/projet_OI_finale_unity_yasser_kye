using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;


[RequireComponent(typeof(Collider2D))]


// CLASSE POUR DES ZONES DÉTECTABLES DU CURSEUR
public class ZoneCurseur : MonoBehaviour
{
    /// <summary>Called by the Curseur when its position enters one of this zone's colliders.</summary>
    public virtual void OnCurseurEnter(Curseur cursor) { }

    /// <summary>Called by the Curseur when its position leaves this zone.</summary>
    public virtual void OnCurseurExit(Curseur cursor) { }

    /// <summary>Called by the Curseur when Trigger() fires while hovering this zone.</summary>
    public virtual void OnCurseurTrigger(Curseur cursor) { }
}

[RequireComponent(typeof(Rigidbody2D))]

// CLASSE POUR LE CURSEUR
public class Curseur : MonoBehaviour
{
    public float vitessePixels = 600f;          // pixels par seconde, joystick a fond
    public Vector2 decalageClic = Vector2.zero; // ajuste le point de clic si besoin (en pixels)

    // Zoom autour du curseur
    public float pasZoom = 0.15f;
    public float zoomMin = 1f;
    public float zoomMax = 3f;

    Collider2D col;
    Camera cameraCanvas;   // reste null si le Canvas est en Screen Space - Overlay
    GameObject survole;    // le bouton sous le curseur
    List<RaycastResult> resultats = new List<RaycastResult>();

    float directionX = 0f; // -1 a 1, donne par le joystick
    float directionY = 0f;

    RectTransform racineZoom;
    float echelleZoom = 1f;

    // Vrai quand le curseur est au-dessus d'un bouton
    public bool SurBouton
    {
        get { return survole != null; }
    }

    void Awake()
    {
        col = GetComponent<Collider2D>();

        Canvas canvas = GetComponentInParent<Canvas>().rootCanvas;
        if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            cameraCanvas = canvas.worldCamera;
        }
    }

    void Start()
    {
        PreparerZoom();
    }

    void Update()
    {
        // Deplacement : le joystick donne une direction, le curseur avance a chaque image
        MoveX(directionX * vitessePixels * Time.deltaTime);
        MoveY(directionY * vitessePixels * Time.deltaTime);

        if (EventSystem.current == null) return;

        // Survol : comme la souris (couleur du bouton, etc.)
        PointerEventData donnees = new PointerEventData(EventSystem.current);
        GameObject bouton = TrouverBouton(donnees);

        if (bouton != survole)
        {
            if (survole != null) ExecuteEvents.Execute(survole, donnees, ExecuteEvents.pointerExitHandler);
            if (bouton != null) ExecuteEvents.Execute(bouton, donnees, ExecuteEvents.pointerEnterHandler);
            survole = bouton;
        }
    }

    /// <summary>Direction horizontale du joystick, entre -1 et 1 (appelee par OscProcess).</summary>
    public void SetDirectionX(float direction)
    {
        directionX = direction;
    }

    /// <summary>Direction verticale du joystick, entre -1 et 1 (appelee par OscProcess).</summary>
    public void SetDirectionY(float direction)
    {
        directionY = direction;
    }

    /// <summary>Move the cursor horizontally by a delta (e.g. from mouse dx or OSC value).</summary>
    public void MoveX(float deltaX)
    {
        Vector3 p = transform.position;
        p.x += deltaX ;
        p.x = Mathf.Clamp(p.x, 0f, Screen.width); // reste dans l'ecran
        transform.position = p;
    }

    /// <summary>Move the cursor vertically by a delta (e.g. from mouse dy or OSC value).</summary>
    public void MoveY(float deltaY)
    {
        Vector3 p = transform.position;
        p.y += deltaY ;
        p.y = Mathf.Clamp(p.y, 0f, Screen.height); // reste dans l'ecran
        transform.position = p;
    }

    /// <summary>
    /// Fire the cursor "click": presses the Canvas button under the cursor,
    /// exactly like a mouse click.
    /// Can also be called remotely (OSC, keyboard, etc.).
    /// </summary>
    public void Trigger()
    {
        if (EventSystem.current == null) return;

        PointerEventData donnees = new PointerEventData(EventSystem.current);
        GameObject bouton = TrouverBouton(donnees);
        if (bouton == null) return;

        donnees.button = PointerEventData.InputButton.Left;
        donnees.clickCount = 1;
        donnees.pointerPress = bouton;
        donnees.pointerPressRaycast = donnees.pointerCurrentRaycast;

        ExecuteEvents.Execute(bouton, donnees, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(bouton, donnees, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(bouton, donnees, ExecuteEvents.pointerClickHandler);
    }

    /// <summary>Zoome ou dezoome le Canvas autour du curseur (cran = crans de l'encodeur).</summary>
    public void Zoomer(int cran)
    {
        if (racineZoom == null) return;

        float nouvelle = Mathf.Clamp(echelleZoom + cran * pasZoom, zoomMin, zoomMax);
        float ratio = nouvelle / echelleZoom;
        echelleZoom = nouvelle;

        // Le point sous le curseur reste au meme endroit a l'ecran
        Vector2 p = transform.position;
        Vector2 centre = p + ((Vector2)racineZoom.position - p) * ratio;

        // Le contenu doit toujours couvrir l'ecran
        float margeX = Screen.width * 0.5f * (echelleZoom - 1f);
        float margeY = Screen.height * 0.5f * (echelleZoom - 1f);
        centre.x = Mathf.Clamp(centre.x, Screen.width * 0.5f - margeX, Screen.width * 0.5f + margeX);
        centre.y = Mathf.Clamp(centre.y, Screen.height * 0.5f - margeY, Screen.height * 0.5f + margeY);

        racineZoom.localScale = new Vector3(echelleZoom, echelleZoom, 1f);
        racineZoom.position = new Vector3(centre.x, centre.y, racineZoom.position.z);
    }

    // Le Canvas est en Overlay : la camera ne peut pas le zoomer.
    // On met donc tout son contenu (sauf le curseur) dans un conteneur qu'on agrandit.
    void PreparerZoom()
    {
        Transform canvas = GetComponentInParent<Canvas>().rootCanvas.transform;

        racineZoom = new GameObject("ZoomRoot", typeof(RectTransform)).GetComponent<RectTransform>();
        racineZoom.SetParent(canvas, false);
        racineZoom.anchorMin = Vector2.zero;
        racineZoom.anchorMax = Vector2.one;
        racineZoom.offsetMin = Vector2.zero;
        racineZoom.offsetMax = Vector2.zero;

        List<Transform> contenu = new List<Transform>();
        foreach (Transform enfant in canvas)
        {
            if (enfant != racineZoom && enfant != transform) contenu.Add(enfant);
        }
        foreach (Transform enfant in contenu)
        {
            enfant.SetParent(racineZoom, true); // garde la position a l'ecran
        }

        racineZoom.SetAsFirstSibling(); // derriere le curseur
    }

    // Cherche le bouton le plus haut sous le curseur (null s'il n'y en a pas)
    GameObject TrouverBouton(PointerEventData donnees)
    {
        donnees.position = RectTransformUtility.WorldToScreenPoint(cameraCanvas, transform.position) + decalageClic;

        resultats.Clear();
        EventSystem.current.RaycastAll(donnees, resultats);

        foreach (RaycastResult r in resultats)
        {
            if (r.gameObject.transform.IsChildOf(transform)) continue; // on ignore le curseur lui-meme

            donnees.pointerCurrentRaycast = r;
            return ExecuteEvents.GetEventHandler<IPointerClickHandler>(r.gameObject);
        }
        return null;
    }


    private void OnTriggerEnter2D(Collider2D other)
    {
        ZoneCurseur zone = other.GetComponentInParent<ZoneCurseur>();
        if (zone != null )
        {
            zone.OnCurseurEnter(this);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        ZoneCurseur zone = other.GetComponentInParent<ZoneCurseur>();
        if (zone != null )
        {
            zone.OnCurseurExit(this);
        }
    }

    
}