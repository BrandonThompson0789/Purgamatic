using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ToolTip : MonoBehaviour
{
    public bool isActive = false;
    public string text;
    private TextMeshProUGUI textBox;
    private RectTransform rectTransform;
    public void Awake(){
        textBox = transform.GetComponentInChildren<TextMeshProUGUI>();
        rectTransform = transform.GetComponent<RectTransform>();
    }
    public void SetText(string text){
        this.text = text;
        textBox.text = text;
        //Set tooltip size to fit text
        rectTransform.sizeDelta = new Vector2(
            textBox.preferredWidth+30, 
            textBox.preferredHeight+30);
        //Do it again!
        rectTransform.sizeDelta = new Vector2(
            textBox.preferredWidth+30, 
            textBox.preferredHeight+30);
        //Ensure tooltip is on top of all other UI elements
        transform.SetAsLastSibling();
    }
    public void show(bool show){
        isActive = show;
        if(!show)
            transform.position = new Vector3(10000, 10000, 10000);
    }
    public void Update(){
        if(isActive){
            Vector2 mousePosition = Input.mousePosition;
            float halfWidth = rectTransform.sizeDelta.x * 0.5f;
            float halfHeight = rectTransform.sizeDelta.y * 0.5f;
            float padding = 5f;
            float cursorGap = 10f;

            // Default behavior: tooltip appears below the cursor.
            Vector2 targetPosition = mousePosition + new Vector2(
                halfWidth + cursorGap,
                -halfHeight - cursorGap
            );

            targetPosition = ClampToScreen(targetPosition, halfWidth, halfHeight, padding);

            // If clamping would place tooltip over the cursor, flip it above.
            if (WouldCoverCursor(targetPosition, mousePosition, halfWidth, halfHeight))
            {
                targetPosition = mousePosition + new Vector2(
                    halfWidth + cursorGap,
                    halfHeight + cursorGap
                );
                targetPosition = ClampToScreen(targetPosition, halfWidth, halfHeight, padding);
            }

            rectTransform.position = targetPosition;
        }
    }

    private Vector2 ClampToScreen(Vector2 position, float halfWidth, float halfHeight, float padding)
    {
        return new Vector2(
            Mathf.Clamp(position.x, halfWidth + padding, Screen.width - halfWidth - padding),
            Mathf.Clamp(position.y, halfHeight + padding, Screen.height - halfHeight - padding)
        );
    }

    private bool WouldCoverCursor(Vector2 tooltipCenter, Vector2 cursorPosition, float halfWidth, float halfHeight)
    {
        return cursorPosition.x >= tooltipCenter.x - halfWidth &&
               cursorPosition.x <= tooltipCenter.x + halfWidth &&
               cursorPosition.y >= tooltipCenter.y - halfHeight &&
               cursorPosition.y <= tooltipCenter.y + halfHeight;
    }
}
