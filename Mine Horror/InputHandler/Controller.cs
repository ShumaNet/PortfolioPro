using System;
using UnityEngine;

public class Controller : MonoBehaviour
{
    [SerializeField] GameObject _player;
    [SerializeField] float _playerSpeed = 10f;
    bool _canMove = true;

    int _curentIndexLine = 0;
    float _distanceSoLine = 6f;

    float targetX;

    
    void Start()
    {

    }


    void Update()
    {
        Run();
        InputHandlerKlaviatura();
        InputHandlerMobile();
        HorizontalMovement();
    }

    void InputHandlerKlaviatura()
    {
        if (_canMove)
        {
          
            //Klaviatura input
            if (Input.GetKeyDown(KeyCode.A) && _curentIndexLine > -1)
            {
                _curentIndexLine--;
               
                HorizontalMovement();
            }
            else if (Input.GetKeyDown(KeyCode.D) && _curentIndexLine < 1)
            {
                _curentIndexLine++;
                
                HorizontalMovement();
            }

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W))
            {
                _player.GetComponent<Rigidbody>().AddForce(Vector3.up * 360f);
            }
        }
    }

    void InputHandlerMobile()
    {
        if (_canMove) {
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    if (touch.position.x < Screen.width / 2 && _curentIndexLine > -1)
                    {
                        _curentIndexLine--;                 
                        HorizontalMovement();
                    }
                    else if (touch.position.x >= Screen.width / 2 && _curentIndexLine < 2)
                    {
                        _curentIndexLine++;
                        HorizontalMovement();
                    }
                }

                if (Input.touchCount > 1)
                {
                    Touch secondTouch = Input.GetTouch(1);
                    if (secondTouch.phase == TouchPhase.Began)
                    {
                        _player.GetComponent<Rigidbody>().AddForce(Vector3.up * 360f);
                    }
                }
            }
        }
    }

    void Run()
    {
       if(_canMove)
            _player.transform.Translate(Vector3.forward * _playerSpeed * Time.deltaTime);
    }

    void HorizontalMovement()
    {
        targetX = _curentIndexLine * _distanceSoLine;
        Vector3 pos = transform.position;
        pos.x = Mathf.MoveTowards(pos.x, targetX, _playerSpeed * Time.deltaTime); 
        transform.position = pos;
    }
}
