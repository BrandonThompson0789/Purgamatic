using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Notification
{
    public string message;
    public Sprite icon;
    public Notification(Sprite icon, string message)
    {
        this.icon = icon;
        this.message = message;
    }
}

public class NotificationManager : MonoBehaviour
{
    [SerializeField] private GameObject notificationPanel;
    [SerializeField] private float fadeDuration = 0.35f;
    [SerializeField] private float displayDuration = 5f;
    private Image notificationIcon;
    private TextMeshProUGUI notificationText;
    private CanvasGroup notificationCanvasGroup;
    private static NotificationManager instance;
    private List<Notification> notifications = new List<Notification>();
    private bool isProcessingNotifications;

    private void Awake()
    {
        instance = this;
        Transform iconTransform = FindChildByName(notificationPanel.transform, "Notification Icon");
        notificationIcon = iconTransform != null ? iconTransform.GetComponent<Image>() : null;
        notificationText = notificationPanel.GetComponentInChildren<TextMeshProUGUI>();
        notificationCanvasGroup = notificationPanel.GetComponent<CanvasGroup>();

        notificationCanvasGroup.alpha = 0f;
        notificationPanel.SetActive(false);
    }

    public static void AddNotification(Notification notification)
    {
        if (instance == null || notification == null)
            return;

        instance.notifications.Add(notification);

        if (!instance.isProcessingNotifications)
            instance.StartCoroutine(instance.ProcessNotifications());
    }

    private IEnumerator ProcessNotifications()
    {
        isProcessingNotifications = true;

        while (notifications.Count > 0)
        {
            Notification current = notifications[0];
            notifications.RemoveAt(0);

            notificationPanel.SetActive(true);
            notificationText.text = current.message;

            if (notificationIcon != null)
            {
                notificationIcon.sprite = current.icon;
                notificationIcon.enabled = current.icon != null;
            }

            yield return StartCoroutine(FadeNotification(0f, 1f, fadeDuration));
            yield return new WaitForSeconds(displayDuration);
            yield return StartCoroutine(FadeNotification(1f, 0f, fadeDuration));

            notificationPanel.SetActive(false);
        }

        isProcessingNotifications = false;
    }

    private IEnumerator FadeNotification(float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            notificationCanvasGroup.alpha = to;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            notificationCanvasGroup.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }

        notificationCanvasGroup.alpha = to;
    }

    private Transform FindChildByName(Transform root, string childName)
    {
        if (root.name == childName)
            return root;

        foreach (Transform child in root)
        {
            Transform found = FindChildByName(child, childName);

            if (found != null)
                return found;
        }

        return null;
    }
}
