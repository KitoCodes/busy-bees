-- Arranges the download's window. Finder keeps the result in a hidden file on the disk.
on run {diskName, appName}
	tell application "Finder"
		tell disk diskName
			open
			set theWindow to container window
			set current view of theWindow to icon view
			set toolbar visible of theWindow to false
			set statusbar visible of theWindow to false
			set bounds of theWindow to {200, 160, 800, 628}
			set options to icon view options of theWindow
			set arrangement of options to not arranged
			set icon size of options to 112
			set text size of options to 14
			set background picture of options to file ".background:background.tiff"
			set position of item appName to {160, 220}
			set position of item "Applications" to {440, 220}
			update without registering applications
			delay 2
			close
		end tell
	end tell
end run
