document.addEventListener('DOMContentLoaded', () => {
    const friendsList = document.getElementById('friendsList');
    const addFriendForm = document.getElementById('addFriendForm');
    const friendNameInput = document.getElementById('friendNameInput');
    const friendPhotoInput = document.getElementById('friendPhotoInput');

    // Функция для получения и отображения списка друзей
    const fetchFriends = async () => {
        const response = await fetch('/api/friends');
        const friends = await response.json();
        
        friendsList.innerHTML = ''; // Очищаем список перед обновлением
        friends.forEach(friend => {
            const li = document.createElement('li');
            li.innerHTML = `
                <img src="${friend.photoUrl}" alt="${friend.name}" style="width:50px; height:50px; border-radius:50%; margin-right:10px;">
                <span>${friend.name}</span>
            `;
            friendsList.appendChild(li);
        });
    };

    // Функция для обработки отправки формы
    addFriendForm.addEventListener('submit', async (e) => {
        e.preventDefault();
        
        const newFriendData = {
            name: friendNameInput.value,
            photoUrl: friendPhotoInput.value
        };

        const response = await fetch('/api/friends', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(newFriendData)
        });

        if (response.ok) {
            friendNameInput.value = '';
            friendPhotoInput.value = '';
            fetchFriends();
        }
    });

    // Загружаем список друзей при первом запуске
    fetchFriends();
});