====================================================================

APP SPECIFICATION QUESTIONNAIRE

====================================================================

Fill in your answers after each ">" marker. Leave blank anything you

are unsure about - I can suggest options. Short answers are fine.



AUTO-FILL FIELDS (resolved per project, not filled by hand)

&#x20; <project-name>  Name of the project folder this file is used in.

&#x20; <repo-name>     Project folder name, lowercased, spaces -> hyphens

&#x20;                 (e.g. "My App" -> my-app).

&#x20; <model>         The AI model currently in use.



&#x20; A plain-text file cannot update itself. These values are resolved

&#x20; by the assistant at the start of each session and confirmed with

&#x20; the user before being used. Override <repo-name> manually if the

&#x20; folder name is not a suitable repository name.



PROJECT: <project-name>

MODEL:   <model>

====================================================================





1\. PROJECT OVERVIEW

\--------------------------------------------------------------------

1.1 What is the app called (working title)?



> Launch*R*



1.2 In one or two sentences, what does the app do and who is it for?



>The app is an icon on the Windows (or MacOS) taskbar that contains other icons for launching apps.



1.3 What problem does it solve, or what is the main goal?



>Taskbars have a finite size and are easily filled. This simple app creates a sub area where like apps can be stored i.e. Internet apps, Art apps etc. and launched from there. Multiple sub icons can be created each with a curated set of apps. 



1.4 Is this a new app, or based on an existing app/screenshot/design?



>As far as I know, this is new.





2\. PLATFORM \& TECH

\--------------------------------------------------------------------

2.1 Where should it run? (tick all that apply)

&#x20;   \[\*] Desktop (Windows / macOS / Linux)

&#x20;   \[ ] Web browser (local server)

&#x20;   \[ ] Mobile (Android / iOS)

&#x20;   \[ ] Command line / terminal

&#x20;   \[ ] Other:



>



2.2 Preferred language or framework (if any)?

&#x20;   (e.g. Python, JavaScript/TypeScript, React, Electron, Flutter, none)



>Whatever is most efficient for the OS



2.3 Any required dependencies, libraries, or versions?



>



2.4 Should it work fully offline on my machine?



>Should definitely work offline as a standard Windows app.





3\. FEATURES \& BEHAVIOUR

\--------------------------------------------------------------------

3.1 List the core features, most important first (numbered).



>Provide icons on the taskbar for groups of user curated apps.



3.2 For each core feature, what should happen step by step?

&#x20;   

>



3.3 What are the nice-to-have features for later?



> Each time an app is launched, a small stylised Yeah! pops up from the app and slowly floats upwards and shrinks to nothing. A reference to a Def Leppard music track for my partner. 



3.4 What is explicitly out of scope (things it must NOT do)?



>



3.5 Any edge cases or error handling that matter to you?



>





4\. DATA \& STORAGE

\--------------------------------------------------------------------

4.1 What data does the app create or manage?



>



4.2 Where should data be stored?

&#x20;   \[\*] Local files (JSON/CSV/SQLite/etc.)

&#x20;   \[ ] Local database

&#x20;   \[ ] Browser storage

&#x20;   \[ ] No storage needed

&#x20;   \[ ] Other:



>



4.3 Does any data need importing/exporting? What format?



>



4.4 Any sample data, files, or assets to include?



>





5\. USER INTERFACE

\--------------------------------------------------------------------

5.1 Describe the main screen(s) and layout.



>The main work area is a pop up window, much as the Windows System Tray that contains multiple icons for curated apps. Multiple Launch*R* icons can be added to the taskbar representing multiple collections. I would like the icon to be customisable.



5.2 Any style, theme, colours, or branding preferences?



>The app should pull it's colour scheme from the current OS theme wherever possible to blend in with the OS



5.3 Any reference apps, screenshots, or examples to match?



>



5.4 Accessibility or screen-size requirements?



>





6\. INTEGRATIONS \& ACCOUNTS

\--------------------------------------------------------------------

6.1 Does it need internet access or external APIs? Which ones?



>



6.2 Does it need logins/user accounts? Local or online?



>



6.3 Any API keys, accounts, or credentials I will need from you?



>



6.4 Any notifications, emails, or scheduled tasks?



>





7\. LOCAL BUILD \& TESTING

\--------------------------------------------------------------------

7.1 Operating system and version you will run it on?



> Windows 11



7.2 Exact steps you want for installing and running it locally?

&#x20;   (e.g. "npm install \&\& npm run dev" or "double-click app.exe")



> Self-contained EXE that runs at OS startup



7.3 How should it be tested?

&#x20;   \[ ] Manual test checklist

&#x20;   \[ ] Automated unit tests

&#x20;   \[\*] Automated end-to-end/UI tests

&#x20;   \[ ] I will test myself

&#x20;   \[ ] Other:



>



7.4 Any must-pass test scenarios or acceptance criteria?



> Must survive OS updates as far as is possible



7.5 Any performance, file-size, or speed requirements?



>





8\. GITHUB \& DELIVERY

\--------------------------------------------------------------------

8.1 GitHub repository name? (defaults to <repo-name> from the project folder; override below if different)



> https://github.com/sonuslucis-debug/<repo-name>



8.2 Repository visibility:

&#x20;   \[ ] Public

&#x20;   \[\*] Private \[Until tested by me]



>



8.3 Your GitHub username or organisation (for the remote URL)?



> sonuslucis-debug



8.4 Licence (choose one or specify):

&#x20;   \[\*] MIT (recommended for open sharing)

&#x20;   \[ ] Apache 2.0

&#x20;   \[ ] GPL 3.0

&#x20;   \[ ] No licence / all rights reserved

&#x20;   \[ ] Other:



>



8.5 Commit message style or branching preference?

&#x20;   (e.g. conventional commits, single main branch)



>



8.6 What should the README include?

&#x20;   \[\*] Description and screenshots

&#x20;   \[\*] Install/run instructions

&#x20;   \[\*] Usage guide

&#x20;   \[\*] Licence and credits

&#x20;   \[ ] Other:



> Credits should include 'Sonus Lucis' for Design and App Direction and the assistant credit in the form 'Built with <model> via Opencode' for code/programming (<model> auto-filled as above)



8.7 Anything that must NOT be committed (secrets, data, large files)?



>





9\. CONSTRAINTS \& NOTES

\--------------------------------------------------------------------

9.1 Deadline or time budget?



>



9.2 Budget for paid services, hosting, or assets?



>



9.3 Anything else I should know?



>





10\. RESOURCES

\--------------------------------------------------------------------

10.1 Directory containing your house style assets (path relative to the project root)?



> \\style



10.2 House style CSS file(s) - file names and what they style?



> house-style-dark.css Dark style and house-style-light.css Light style



10.3 Font file(s) - names, weights/styles, and licence if known?



> \\style\\Font Montserrat



Black, Bold, ExtraBold, Light, Medium, Regular, Semibold, Thin and Ultralight



Standard OFL licence from Google Fonts.



10.4 How should these assets be included?

&#x20;   \[\*] Copy into the project (self-contained)

&#x20;   \[ ] Reference from the original directory

&#x20;   \[ ] Convert/integrate into the app's framework

&#x20;   \[ ] Other:



>



10.5 Any other assets in that directory to use (logo, icons, images)?



> A logo image will be supplied, look for \\style\\<app name>\_logo.png





====================================================================

When finished, save this file and tell me it is ready. I will read

your answers and propose the app specification and build plan.

====================================================================



