using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class Inventory : MonoBehaviour {

	[System.Serializable]
	public class Item
	{
		public string name;
		public Texture icon;
		public int blockIndex = 1;
	}

	public int selection = 1;
	public RawImage[] equipSlots = new RawImage[5];
	public Item[] itemLibrary = new Item[5];
	public Text itemNameDisplay;
	public RawImage selectionIcon;
	
	// Update is called once per frame
	void Update () {
		itemNameDisplay.text = itemLibrary [selection - 1].name;

		for (int i = 0; i < equipSlots.Length; i++) {
			equipSlots [i].texture = itemLibrary [i].icon;
		}
		if (Input.GetKey("1")) {
			selection = 1;
			selectionIcon.rectTransform.anchoredPosition = new Vector2 (-200, 0);//, selectionIcon.uvRect.width, selectionIcon.uvRect.height);
		}
		if (Input.GetKey("2")) {
			selection = 2;
			selectionIcon.rectTransform.anchoredPosition = new Vector2 (-100, 0);//, selectionIcon.uvRect.width, selectionIcon.uvRect.height);
		}
		if (Input.GetKey("3")) {
			selection = 3;
			selectionIcon.rectTransform.anchoredPosition = new Vector2(0, 0);//, selectionIcon.uvRect.width, selectionIcon.uvRect.height);
		}
		if (Input.GetKey("4")) {
			selection = 4;
			selectionIcon.rectTransform.anchoredPosition = new Vector2 (100, 0);//, selectionIcon.uvRect.width, selectionIcon.uvRect.height);
		}
		if (Input.GetKey("5")) {
			selection = 5;
			selectionIcon.rectTransform.anchoredPosition = new Vector2 (200, 0);//, selectionIcon.uvRect.width, selectionIcon.uvRect.height);
		}
	}
}
