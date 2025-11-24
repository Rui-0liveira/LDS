export interface StandFeedPost {
  id?: string;
  text: string;
  createdAt: string;
  standId?: string;
}

export interface CreateFeedPostDto {
  text: string;
}
