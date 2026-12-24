namespace Editor
{
	/// <summary>
	/// What the button under the publications list does for the selected map: creates a publication or opens the page of
	/// the one the map already has.
	/// </summary>
	public readonly struct PublicationButtonState
	{
		/// <summary>True to open the page, false to create a publication.</summary>
		public bool OpensPage { get; }

		public bool IsEnabled { get; }

		private PublicationButtonState(bool opensPage, bool isEnabled)
		{
			OpensPage = opensPage;
			IsEnabled = isEnabled;
		}

		/// <param name="pageUrl">Empty while the publication has not been read from the vendor yet.</param>
		public static PublicationButtonState Resolve(
			bool hasPublication,
			string pageUrl,
			bool isBuildReady,
			bool isBusy,
			bool isSignedIn)
		{
			// Opening a page needs neither a current build nor a sign-in in MapBuilder: right after a publication is
			// created its map always asks for a rebuild.
			return hasPublication
				? new PublicationButtonState(opensPage: true, isEnabled: !string.IsNullOrEmpty(pageUrl))
				: new PublicationButtonState(opensPage: false, isEnabled: isBuildReady && !isBusy && isSignedIn);
		}
	}
}
