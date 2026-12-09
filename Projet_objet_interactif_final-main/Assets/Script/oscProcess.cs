using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using extOSC;

public class OscProcess : MonoBehaviour
{
    public GameManager gameManager;
    public Curseur curseur;
    public OSCReceiver oscReceiver;
    public OSCTransmitter oscTransmitter;

    // Joystick : valeur recue (0 a 255) -> valeur ajustee (-1 a 1)
    public int joyInMin = 0;
    public int joyInMax = 255;
    public float joyOutMin = -1.0f;
    public float joyOutMax = 1.0f;

    // Valeurs de repos du joystick (0 a 255)
    public int joyCentreX = 136;
    public int joyCentreY = 150;

    public float deadZone = 0.1f; // ignore le bruit autour du centre
    public bool inverserX = true;
    public bool inverserY = false;
    public bool inverserZoom = false;

    bool delAllumee = false; // derniere valeur envoyee a la DEL

    // Start is called before the first frame update
    void Start()
    {
        oscReceiver.Bind("/joy/x", TraiterMessageJoystickX);
        oscReceiver.Bind("/joy/y", TraiterMessageJoystickY);
        oscReceiver.Bind("/enc/rot", TraiterMessageEncodeur);
        oscReceiver.Bind("/but0", TraiterMessageBut0);

        Application.targetFrameRate = 60; // evite d'inonder Pd d'un message par image
    }

    // Update is called once per frame
    void Update()
    {
        // La DEL s'allume quand le curseur est sur un symbole
        // (on n'envoie que lorsque l'etat change, pour ne pas surcharger Pd et l'Arduino)
        if (curseur.SurBouton != delAllumee)
        {
            delAllumee = curseur.SurBouton;

            var oscMessage = new OSCMessage("/lumiere");
            oscMessage.AddValue(OSCValue.Int(delAllumee ? 1 : 0)); // Ajoute l'entier 1 ou 0
            oscTransmitter.Send(oscMessage); // Envoyer le message
        }
    }

    // Ajuste une valeur du joystick (meme formule que dans tes projets)
    float AjusterJoystick(int valeur)
    {
        float ajustee = (
            ((float)valeur - joyInMin) / (joyInMax - joyInMin) * (joyOutMax - joyOutMin) + joyOutMin
        );
        return ajustee;
    }

    // Enleve la valeur de repos, limite a -1..1 et ignore la zone morte
    float CentrerJoystick(int valeur, int centre)
    {
        float centree = Mathf.Clamp(AjusterJoystick(valeur) - AjusterJoystick(centre), -1f, 1f);
        return Mathf.Abs(centree) < deadZone ? 0f : centree;
    }

    void TraiterMessageJoystickX(OSCMessage message)
    {
        // Validez qu'il y a bien le nombre attendu d'arguments (1 dans l'exemple) :
        if (message.Values.Count != 1)
        {
            Debug.Log("Le message " + message.Address + " n'a pas le bon nombre d'arguments");
            return; // Quitte la fonction sans exécuter la suite
        }

        // Vérifiez que l'argument est du type attendu (int dans l'exemple) :
        if (message.Values[0].Type != OSCValueType.Int)
        {
            Debug.Log("Le premier argument du message " + message.Address + " n'est pas un entier");
            return; // Quitte la fonction sans exécuter la suite
        }

        // Récupérer la valeur de l'argument :
        int valeur = message.Values[0].IntValue;

        // Ajustement de la valeur
        float ajustee = CentrerJoystick(valeur, joyCentreX);
        if (inverserX) ajustee = -ajustee;

        // DESTINATION
        curseur.SetDirectionX(ajustee);
    }

    void TraiterMessageJoystickY(OSCMessage message)
    {
        // Validez qu'il y a bien le nombre attendu d'arguments (1 dans l'exemple) :
        if (message.Values.Count != 1)
        {
            Debug.Log("Le message " + message.Address + " n'a pas le bon nombre d'arguments");
            return; // Quitte la fonction sans exécuter la suite
        }

        // Vérifiez que l'argument est du type attendu (int dans l'exemple) :
        if (message.Values[0].Type != OSCValueType.Int)
        {
            Debug.Log("Le premier argument du message " + message.Address + " n'est pas un entier");
            return; // Quitte la fonction sans exécuter la suite
        }

        // Récupérer la valeur de l'argument :
        int valeur = message.Values[0].IntValue;

        // Ajustement de la valeur
        float ajustee = CentrerJoystick(valeur, joyCentreY);
        if (inverserY) ajustee = -ajustee;

        // DESTINATION
        curseur.SetDirectionY(ajustee);
    }

    void TraiterMessageEncodeur(OSCMessage message)
    {
        // Validez qu'il y a bien le nombre attendu d'arguments (1 dans l'exemple) :
        if (message.Values.Count != 1)
        {
            Debug.Log("Le message " + message.Address + " n'a pas le bon nombre d'arguments");
            return; // Quitte la fonction sans exécuter la suite
        }

        // Vérifiez que l'argument est du type attendu (int dans l'exemple) :
        if (message.Values[0].Type != OSCValueType.Int)
        {
            Debug.Log("Le premier argument du message " + message.Address + " n'est pas un entier");
            return; // Quitte la fonction sans exécuter la suite
        }

        // Récupérer la valeur de l'argument :
        int valeur = message.Values[0].IntValue;

        // DESTINATION
        curseur.Zoomer(inverserZoom ? -valeur : valeur);
    }

    void TraiterMessageBut0(OSCMessage message)
    {
        // Validez qu'il y a bien le nombre attendu d'arguments (1 dans l'exemple) :
        if (message.Values.Count != 1)
        {
            Debug.Log("Le message " + message.Address + " n'a pas le bon nombre d'arguments");
            return; // Quitte la fonction sans exécuter la suite
        }

        // Vérifiez que l'argument est du type attendu (int dans l'exemple) :
        if (message.Values[0].Type != OSCValueType.Int)
        {
            Debug.Log("Le premier argument du message " + message.Address + " n'est pas un entier");
            return; // Quitte la fonction sans exécuter la suite
        }

        // Récupérer la valeur de l'argument :
        int valeur = message.Values[0].IntValue;

        // Deboguer
        // Debug.Log("Reçu : " + message.Address + " " + valeur);

        // FAIRE DE QUOI AVEC LA VARIABLE VALEUR ICI !
        if (valeur == 1)
        {
            curseur.Trigger(); // clique sur le symbole sous le curseur
        }
    }

    // Les boutons des symboles appellent OnMouseExit dans leur onClick (Inspector)
    public void OnMouseOver()
    {
        delAllumee = true;
        var oscMessage = new OSCMessage("/lumiere");
        oscMessage.AddValue(OSCValue.Int(1));
        oscTransmitter.Send(oscMessage);
    }

    public void OnMouseExit()
    {
        delAllumee = false;
        var oscMessage = new OSCMessage("/lumiere");
        oscMessage.AddValue(OSCValue.Int(0));
        oscTransmitter.Send(oscMessage);
    }
}