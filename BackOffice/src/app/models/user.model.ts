export type UserType = 'Admin' | 'Event' | 'Stand' | 'Client';

export interface BaseUser {
    id: string;
    email: string;
    name: string;
    userType: UserType;
}

export interface AdminUser extends BaseUser { userType: 'Admin'; role: string; }
export interface EventUser extends BaseUser { userType: 'Event'; venueName: string; startAt: string; endAt: string; }
export interface StandUser extends BaseUser {
    userType: 'Stand';
    standStatus: string;
    grade?: number | null;
    standType: string;
    averageDeliveryTime?: number | null;
    eventId: string;
}
export interface ClientUser extends BaseUser { userType: 'Client'; }

export type CurrentUser = AdminUser | EventUser | StandUser | ClientUser;
