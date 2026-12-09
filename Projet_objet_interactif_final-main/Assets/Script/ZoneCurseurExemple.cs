using UnityEngine;


public class ZoneCurseurExemple : ZoneCurseur
{
    private SpriteRenderer _renderer;
    private Color _original;

    protected virtual void Awake()
    {
        _renderer = GetComponent<SpriteRenderer>();
        if (_renderer != null) _original = _renderer.color;
    }

    public override void OnCurseurEnter(Curseur cursor)
    {
         if (_renderer != null) _renderer.color = Color.yellow;
    }
    public override void OnCurseurExit(Curseur cursor)  {
         if (_renderer != null) _renderer.color = _original;
    } 

    public override void OnCurseurTrigger(Curseur cursor)
    {
        gameObject.SetActive(false);
    }
}